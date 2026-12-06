using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Mill;

public record CreateMillBatchCommand(Guid SeasonId, UpsertMillBatchPayload Data) : IRequest<MillBatchDto>;

public class CreateMillBatchCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateMillBatchCommand, MillBatchDto>
{
    public async Task<MillBatchDto> Handle(
        CreateMillBatchCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        if (request.Data.AllocationMode == MillAllocationMode.SeasonUnallocated && !isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can log unallocated season-wide mill batches.");
        }

        var batch = new MillBatch
        {
            SeasonId = request.SeasonId,
            CreatedByUserId = userId
        };

        var fieldNames = await PopulateBatchAndAllocationsAsync(
            dbContext, batch, request.SeasonId, userId, request.Data, cancellationToken);

        dbContext.MillBatches.Add(batch);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MillBatchMapper.ToDto(batch, fieldNames);
    }

    internal static async Task<Dictionary<Guid, string>> PopulateBatchAndAllocationsAsync(
        IApplicationDbContext dbContext,
        MillBatch batch,
        Guid seasonId,
        Guid userId,
        UpsertMillBatchPayload data,
        CancellationToken cancellationToken)
    {
        batch.SeasonMillId = data.SeasonMillId;
        string? savedMillName = null;
        if (data.SeasonMillId.HasValue)
        {
            var savedMill = await dbContext.SeasonMills
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == data.SeasonMillId.Value && m.SeasonId == seasonId, cancellationToken)
                ?? throw new NotFoundException("Selected season mill was not found.");
            savedMillName = savedMill.Name;
        }

        batch.MillDate = data.MillDate;
        batch.MillName = string.IsNullOrWhiteSpace(data.MillName) ? savedMillName : data.MillName.Trim();
        batch.OlivesWeightKg = data.OlivesWeightKg;
        batch.OilProducedKg = data.OilProducedKg;
        batch.PaymentMethod = data.PaymentMethod;
        batch.MillRetainedOilKg = data.PaymentMethod == MillPaymentMethod.Cash ? 0m : data.MillRetainedOilKg;
        batch.MillRetainedPercent = data.PaymentMethod == MillPaymentMethod.Cash ? null : data.MillRetainedPercent;
        batch.MillCashFeeNet = data.PaymentMethod == MillPaymentMethod.OilRetention ? 0m : data.MillCashFeeNet;
        batch.MillCashVatAmount = data.PaymentMethod == MillPaymentMethod.OilRetention ? 0m : data.MillCashVatAmount;
        batch.QualityGrade = data.QualityGrade;
        batch.AcidityPercent = data.AcidityPercent;
        batch.ExtractionTempClass = data.ExtractionTempClass;
        batch.ExtractionTempCelsius = data.ExtractionTempCelsius;
        batch.AllocationMode = data.AllocationMode;
        batch.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();

        batch.RecalculateTotals();

        var fieldNames = new Dictionary<Guid, string>();
        var inputs = data.FieldAllocations ?? [];
        if (inputs.Count == 0)
        {
            return fieldNames;
        }

        foreach (var item in inputs)
        {
            var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, item.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
            fieldNames[field.Id] = field.Name;
        }

        var shares = await ResolveSharePercentagesAsync(dbContext, seasonId, data.AllocationMode, inputs, cancellationToken);

        decimal allocatedOlivesSum = 0m;
        decimal allocatedGrossSum = 0m;
        decimal allocatedNetSum = 0m;
        decimal allocatedCashSum = 0m;

        for (var i = 0; i < inputs.Count; i++)
        {
            var isLast = i == inputs.Count - 1;
            var fieldId = inputs[i].FieldId;
            var share = shares[i];
            var ratio = share / 100m;

            var allocOlives = isLast
                ? Math.Max(0m, batch.OlivesWeightKg - allocatedOlivesSum)
                : Math.Round(batch.OlivesWeightKg * ratio, 2, MidpointRounding.AwayFromZero);

            var allocGross = isLast
                ? Math.Max(0m, batch.OilProducedKg - allocatedGrossSum)
                : Math.Round(batch.OilProducedKg * ratio, 2, MidpointRounding.AwayFromZero);

            var allocNet = isLast
                ? Math.Max(0m, batch.NetOilReceivedKg - allocatedNetSum)
                : Math.Round(batch.NetOilReceivedKg * ratio, 2, MidpointRounding.AwayFromZero);

            var allocCash = isLast
                ? Math.Max(0m, batch.MillCashFeeTotal - allocatedCashSum)
                : Math.Round(batch.MillCashFeeTotal * ratio, 2, MidpointRounding.AwayFromZero);

            allocatedOlivesSum += allocOlives;
            allocatedGrossSum += allocGross;
            allocatedNetSum += allocNet;
            allocatedCashSum += allocCash;

            batch.FieldAllocations.Add(new MillBatchField
            {
                MillBatchId = batch.Id,
                FieldId = fieldId,
                SharePercent = share,
                AllocatedOlivesKg = allocOlives,
                AllocatedGrossOilKg = allocGross,
                AllocatedNetOilKg = allocNet,
                AllocatedCashFee = allocCash
            });
        }

        return fieldNames;
    }

    private static async Task<List<decimal>> ResolveSharePercentagesAsync(
        IApplicationDbContext dbContext,
        Guid seasonId,
        MillAllocationMode mode,
        IReadOnlyList<MillFieldAllocationInput> inputs,
        CancellationToken cancellationToken)
    {
        if (mode == MillAllocationMode.SingleField)
        {
            return [100m];
        }

        if (inputs.All(x => x.CustomSharePercent is > 0m))
        {
            var sum = inputs.Sum(x => x.CustomSharePercent!.Value);
            if (Math.Abs(sum - 100m) > 0.1m)
            {
                throw new ValidationException("Custom field share percentages must sum to 100%.");
            }

            var customList = inputs.Select(x => Math.Round(x.CustomSharePercent!.Value, 3)).ToList();
            customList[^1] = 100m - customList.Take(customList.Count - 1).Sum();
            return customList;
        }

        var fieldIds = inputs.Select(x => x.FieldId).ToList();
        var harvestLogs = await dbContext.HarvestLogs
            .AsNoTracking()
            .Where(h => h.SeasonId == seasonId && fieldIds.Contains(h.FieldId))
            .ToListAsync(cancellationToken);

        var weightsByField = fieldIds.ToDictionary(
            id => id,
            id =>
            {
                var fl = harvestLogs.Where(h => h.FieldId == id).ToList();
                var kg = fl.Sum(h => h.EstimatedTotalKg ?? 0m);
                return kg > 0m ? kg : fl.Sum(h => h.ContainerCount);
            });

        var totalBasis = weightsByField.Values.Sum();
        var shares = new List<decimal>(inputs.Count);

        if (totalBasis <= 0m)
        {
            var equalShare = Math.Round(100m / inputs.Count, 3, MidpointRounding.AwayFromZero);
            for (var i = 0; i < inputs.Count - 1; i++)
            {
                shares.Add(equalShare);
            }
            shares.Add(100m - shares.Sum());
            return shares;
        }

        for (var i = 0; i < inputs.Count - 1; i++)
        {
            var rawShare = Math.Round(weightsByField[inputs[i].FieldId] / totalBasis * 100m, 3, MidpointRounding.AwayFromZero);
            shares.Add(rawShare);
        }

        shares.Add(Math.Max(0m, 100m - shares.Sum()));
        return shares;
    }
}

public record UpdateMillBatchCommand(Guid SeasonId, Guid BatchId, UpsertMillBatchPayload Data)
    : IRequest<MillBatchDto>;

public class UpdateMillBatchCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateMillBatchCommand, MillBatchDto>
{
    public async Task<MillBatchDto> Handle(
        UpdateMillBatchCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var batch = await dbContext.MillBatches
            .Include(b => b.FieldAllocations)
            .FirstOrDefaultAsync(
                b => b.Id == request.BatchId && b.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Olive mill batch was not found.");

        if (!isSeasonOwner && batch.CreatedByUserId != userId)
        {
            throw new ForbiddenAccessException("You do not have permission to edit this mill batch.");
        }

        foreach (var existingAlloc in batch.FieldAllocations.ToList())
        {
            dbContext.MillBatchFields.Remove(existingAlloc);
        }
        batch.FieldAllocations.Clear();

        var fieldNames = await CreateMillBatchCommandHandler.PopulateBatchAndAllocationsAsync(
            dbContext, batch, request.SeasonId, userId, request.Data, cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        return MillBatchMapper.ToDto(batch, fieldNames);
    }
}

public record DeleteMillBatchCommand(Guid SeasonId, Guid BatchId) : IRequest;

public class DeleteMillBatchCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteMillBatchCommand>
{
    public async Task Handle(DeleteMillBatchCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var batch = await dbContext.MillBatches
            .FirstOrDefaultAsync(
                b => b.Id == request.BatchId && b.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Olive mill batch was not found.");

        if (!isSeasonOwner && batch.CreatedByUserId != userId)
        {
            throw new ForbiddenAccessException("You do not have permission to delete this mill batch.");
        }

        dbContext.MillBatches.Remove(batch);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
