using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Harvests;

public record CreateHarvestLogCommand(Guid SeasonId, UpsertHarvestLogPayload Data) : IRequest<HarvestLogDto>;

public class CreateHarvestLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateHarvestLogCommand, HarvestLogDto>
{
    public async Task<HarvestLogDto> Handle(
        CreateHarvestLogCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var userProfile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Producer profile was not found.");

        var log = new HarvestLog
        {
            SeasonId = request.SeasonId,
            FieldId = field.Id,
            LoggedByUserId = userProfile.Id
        };

        ApplyHarvestPayload(log, request.Data, userProfile);
        dbContext.HarvestLogs.Add(log);

        var plan = await dbContext.SeasonFieldPlans
            .FirstOrDefaultAsync(
                p => p.SeasonId == request.SeasonId && p.FieldId == field.Id,
                cancellationToken);

        if (plan is not null && plan.Status == FieldPlanStatus.Planned)
        {
            plan.Status = FieldPlanStatus.InProgress;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return HarvestLogMapper.ToDto(log, field.Name, userProfile.DisplayName);
    }

    internal static void ApplyHarvestPayload(
        HarvestLog log,
        UpsertHarvestLogPayload data,
        UserProfile profile)
    {
        var unitWeight = data.UnitWeightKg;
        if (!unitWeight.HasValue)
        {
            unitWeight = data.ContainerType switch
            {
                HarvestContainerType.Sack => profile.DefaultSackWeightKg,
                HarvestContainerType.CrateBasket => profile.DefaultCrateWeightKg,
                _ => null
            };
        }

        log.FieldId = data.FieldId;
        log.HarvestDate = data.HarvestDate;
        log.CrewName = string.IsNullOrWhiteSpace(data.CrewName) ? null : data.CrewName.Trim();
        log.ContainerType = data.ContainerType;
        log.ContainerCount = data.ContainerCount;
        log.UnitWeightKg = unitWeight;
        log.EstimatedTotalKg = data.EstimatedTotalKg;

        if (!log.EstimatedTotalKg.HasValue)
        {
            log.CalculateEstimatedWeight();
        }

        log.DaysCount = data.DaysCount;
        log.WorkersCount = data.WorkersCount;
        log.HasPaidWorkers = data.HasPaidWorkers;
        log.PaidWorkerDays = data.HasPaidWorkers ? data.PaidWorkerDays : null;
        log.LaborTotalCost = data.HasPaidWorkers ? data.LaborTotalCost : null;
        log.UnpaidFamilyWorkerDays = data.UnpaidFamilyWorkerDays;
        log.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
    }
}

public record UpdateHarvestLogCommand(Guid SeasonId, Guid LogId, UpsertHarvestLogPayload Data)
    : IRequest<HarvestLogDto>;

public class UpdateHarvestLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateHarvestLogCommand, HarvestLogDto>
{
    public async Task<HarvestLogDto> Handle(
        UpdateHarvestLogCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var log = await dbContext.HarvestLogs
            .Include(h => h.Field)
            .Include(h => h.LoggedByUser)
            .FirstOrDefaultAsync(
                h => h.Id == request.LogId && h.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Harvest entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, log.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        string? resolvedFieldName = log.Field?.Name;
        if (request.Data.FieldId != log.FieldId)
        {
            var (newField, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
            resolvedFieldName = newField.Name;
        }

        var userProfile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstAsync(u => u.Id == userId, cancellationToken);

        CreateHarvestLogCommandHandler.ApplyHarvestPayload(log, request.Data, userProfile);
        await dbContext.SaveChangesAsync(cancellationToken);

        return HarvestLogMapper.ToDto(log, resolvedFieldName);
    }
}

public record DeleteHarvestLogCommand(Guid SeasonId, Guid LogId) : IRequest;

public class DeleteHarvestLogCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteHarvestLogCommand>
{
    public async Task Handle(DeleteHarvestLogCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var log = await dbContext.HarvestLogs
            .FirstOrDefaultAsync(
                h => h.Id == request.LogId && h.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Harvest entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, log.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        dbContext.HarvestLogs.Remove(log);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
