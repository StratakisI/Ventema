using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Common;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Mill;

public record GetMillBatchesQuery(Guid SeasonId, Guid? FieldId = null) : IRequest<SeasonMillOverviewDto>;

public class GetMillBatchesQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMillBatchesQuery, SeasonMillOverviewDto>
{
    public async Task<SeasonMillOverviewDto> Handle(
        GetMillBatchesQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (_, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        if (request.FieldId.HasValue && !accessibleFieldIds.Contains(request.FieldId.Value))
        {
            throw new ForbiddenAccessException("You do not have access to this field.");
        }

        IQueryable<MillBatch> query = dbContext.MillBatches
            .AsNoTracking()
            .Include(b => b.FieldAllocations)
                .ThenInclude(a => a.Field)
            .Where(b => b.SeasonId == request.SeasonId);

        if (!isSeasonOwner)
        {
            query = query.Where(b => b.FieldAllocations.Any(a => accessibleFieldIds.Contains(a.FieldId)));
        }

        if (request.FieldId.HasValue)
        {
            query = query.Where(b => b.FieldAllocations.Any(a => a.FieldId == request.FieldId.Value));
        }

        var batches = await query
            .OrderByDescending(b => b.MillDate)
            .ThenByDescending(b => b.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var dtos = batches.Select(b => MillBatchMapper.ToDto(b)).ToList();

        var totalOlives = batches.Sum(b => b.OlivesWeightKg);
        var totalGrossOil = batches.Sum(b => b.OilProducedKg);
        var totalNetOil = batches.Sum(b => b.NetOilReceivedKg);
        var avgYield = totalOlives > 0
            ? Math.Round(totalGrossOil / totalOlives * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        return new SeasonMillOverviewDto(
            SeasonId: request.SeasonId,
            TotalOlivesPressedKg: totalOlives,
            TotalGrossOilKg: totalGrossOil,
            TotalNetOilKg: totalNetOil,
            TotalNetOilLiters: OliveUnits.OilKgToLiters(totalNetOil),
            TotalNetOilTins: OliveUnits.OilKgToTins(totalNetOil),
            AverageYieldPercent: avgYield,
            TotalMillRetainedOilKg: batches.Sum(b => b.MillRetainedOilKg),
            TotalMillCashFees: batches.Sum(b => b.MillCashFeeTotal),
            Batches: dtos);
    }
}
