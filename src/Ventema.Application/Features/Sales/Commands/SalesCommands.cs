using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Sales;

public record CreateOilSaleCommand(Guid SeasonId, UpsertOilSalePayload Data) : IRequest<OilSaleDto>;

public class CreateOilSaleCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateOilSaleCommand, OilSaleDto>
{
    public async Task<OilSaleDto> Handle(
        CreateOilSaleCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        string? fieldName = null;
        if (request.Data.FieldId.HasValue)
        {
            var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, request.Data.FieldId.Value, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
            fieldName = field.Name;
        }
        else if (!isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can log unallocated season-wide oil sales.");
        }

        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Producer profile was not found.");

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        var stock = await SalesStockCalculator.ComputeSeasonStockAsync(
            dbContext,
            request.SeasonId,
            userId,
            isSeasonOwner,
            accessibleFieldIds,
            request.Data.FieldId,
            excludeSaleId: null,
            cancellationToken);

        if (request.Data.QuantityOilKg > stock.AvailableUnsoldOilKg)
        {
            throw new ConflictException(
                $"Cannot sell {request.Data.QuantityOilKg:0.##} kg. Only {stock.AvailableUnsoldOilKg:0.##} kg of unsold oil is available.");
        }

        var entity = new OilSale
        {
            SeasonId = request.SeasonId
        };

        OilSaleMapper.ApplyPayload(entity, request.Data, profile);
        dbContext.OilSales.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return OilSaleMapper.ToDto(entity, fieldName);
    }
}

public record UpdateOilSaleCommand(Guid SeasonId, Guid SaleId, UpsertOilSalePayload Data) : IRequest<OilSaleDto>;

public class UpdateOilSaleCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateOilSaleCommand, OilSaleDto>
{
    public async Task<OilSaleDto> Handle(
        UpdateOilSaleCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var entity = await dbContext.OilSales
            .FirstOrDefaultAsync(
                s => s.Id == request.SaleId && s.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Oil sale entry was not found.");

        if (entity.FieldId.HasValue)
        {
            await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, entity.FieldId.Value, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
        }
        else if (!isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can modify season-wide oil sales.");
        }

        string? fieldName = null;
        if (request.Data.FieldId.HasValue)
        {
            var (targetField, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, request.Data.FieldId.Value, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
            fieldName = targetField.Name;
        }

        var profile = await dbContext.UserProfiles
            .AsNoTracking()
            .FirstAsync(u => u.Id == userId, cancellationToken);

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        var stock = await SalesStockCalculator.ComputeSeasonStockAsync(
            dbContext,
            request.SeasonId,
            userId,
            isSeasonOwner,
            accessibleFieldIds,
            request.Data.FieldId,
            excludeSaleId: entity.Id,
            cancellationToken);

        if (request.Data.QuantityOilKg > stock.AvailableUnsoldOilKg)
        {
            throw new ConflictException(
                $"Cannot sell {request.Data.QuantityOilKg:0.##} kg. Only {stock.AvailableUnsoldOilKg:0.##} kg of unsold oil is available.");
        }

        OilSaleMapper.ApplyPayload(entity, request.Data, profile);
        await dbContext.SaveChangesAsync(cancellationToken);

        return OilSaleMapper.ToDto(entity, fieldName);
    }
}

public record DeleteOilSaleCommand(Guid SeasonId, Guid SaleId) : IRequest;

public class DeleteOilSaleCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteOilSaleCommand>
{
    public async Task Handle(DeleteOilSaleCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var entity = await dbContext.OilSales
            .FirstOrDefaultAsync(
                s => s.Id == request.SaleId && s.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Oil sale entry was not found.");

        if (entity.FieldId.HasValue)
        {
            await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
                dbContext, entity.FieldId.Value, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);
        }
        else if (!isSeasonOwner)
        {
            throw new ForbiddenAccessException("Only the season owner can delete season-wide oil sales.");
        }

        dbContext.OilSales.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}

public record CreateOilDistributionCommand(Guid SeasonId, CreateOilDistributionPayload Data) : IRequest<OilDistributionDto>;

public class CreateOilDistributionCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateOilDistributionCommand, OilDistributionDto>
{
    public async Task<OilDistributionDto> Handle(
        CreateOilDistributionCommand request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, request.Data.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        var entity = new OilDistribution
        {
            SeasonId = request.SeasonId,
            FieldId = field.Id,
            DistributionType = request.Data.DistributionType,
            StakeholderId = request.Data.StakeholderId,
            RecipientName = string.IsNullOrWhiteSpace(request.Data.RecipientName) ? null : request.Data.RecipientName.Trim(),
            DeliveryDate = request.Data.DeliveryDate,
            QuantityOilKg = Math.Round(request.Data.QuantityOilKg, 2, MidpointRounding.AwayFromZero),
            Notes = string.IsNullOrWhiteSpace(request.Data.Notes) ? null : request.Data.Notes.Trim()
        };

        dbContext.OilDistributions.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return OilDistributionMapper.ToDto(entity, field.Name);
    }
}

public record DeleteOilDistributionCommand(Guid SeasonId, Guid DistributionId) : IRequest;

public class DeleteOilDistributionCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteOilDistributionCommand>
{
    public async Task Handle(DeleteOilDistributionCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var entity = await dbContext.OilDistributions
            .FirstOrDefaultAsync(
                d => d.Id == request.DistributionId && d.SeasonId == request.SeasonId,
                cancellationToken)
            ?? throw new NotFoundException("Oil distribution entry was not found.");

        await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext, entity.FieldId, userId, FieldAccessRole.Editor, cancellationToken: cancellationToken);

        dbContext.OilDistributions.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
