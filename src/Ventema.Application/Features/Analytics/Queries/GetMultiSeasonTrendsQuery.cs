using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Analytics;

public record GetMultiSeasonTrendsQuery(Guid? FieldId = null) : IRequest<MultiSeasonTrendsDto>;

public class GetMultiSeasonTrendsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMultiSeasonTrendsQuery, MultiSeasonTrendsDto>
{
    private const decimal SwingThresholdPercent = 30m;

    public async Task<MultiSeasonTrendsDto> Handle(
        GetMultiSeasonTrendsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        if (request.FieldId.HasValue && !accessibleFieldIds.Contains(request.FieldId.Value))
        {
            throw new ForbiddenAccessException("You do not have access to this field.");
        }

        var scopeFieldIds = request.FieldId.HasValue
            ? new HashSet<Guid> { request.FieldId.Value }
            : accessibleFieldIds;

        var ownerIds = await dbContext.Fields
            .AsNoTracking()
            .Where(f => scopeFieldIds.Contains(f.Id))
            .Select(f => f.OwnerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var seasons = await dbContext.HarvestSeasons
            .AsNoTracking()
            .Where(s => s.OwnerId == userId || ownerIds.Contains(s.OwnerId))
            .OrderBy(s => s.StartYear)
            .ToListAsync(cancellationToken);

        var seasonIds = seasons.Select(s => s.Id).ToList();

        var harvests = await dbContext.HarvestLogs.AsNoTracking()
            .Where(h => seasonIds.Contains(h.SeasonId) && scopeFieldIds.Contains(h.FieldId))
            .ToListAsync(cancellationToken);

        var allocations = await dbContext.MillBatchFields.AsNoTracking()
            .Where(a => seasonIds.Contains(a.MillBatch.SeasonId) && scopeFieldIds.Contains(a.FieldId))
            .Select(a => new
            {
                a.MillBatch.SeasonId,
                a.AllocatedOlivesKg,
                a.AllocatedGrossOilKg,
                a.AllocatedNetOilKg,
                a.AllocatedCashFee
            })
            .ToListAsync(cancellationToken);

        var care = await dbContext.FieldCareLogs.AsNoTracking()
            .Where(c => seasonIds.Contains(c.SeasonId) && scopeFieldIds.Contains(c.FieldId))
            .ToListAsync(cancellationToken);

        var water = await dbContext.WaterLogs.AsNoTracking()
            .Where(w => seasonIds.Contains(w.SeasonId) && scopeFieldIds.Contains(w.FieldId))
            .ToListAsync(cancellationToken);

        var sales = await dbContext.OilSales.AsNoTracking()
            .Where(s => seasonIds.Contains(s.SeasonId) && s.FieldId.HasValue && scopeFieldIds.Contains(s.FieldId.Value))
            .ToListAsync(cancellationToken);

        var points = new List<SeasonTrendPointDto>();
        decimal? previousNetOil = null;

        foreach (var season in seasons)
        {
            var sHarvests = harvests.Where(h => h.SeasonId == season.Id).ToList();
            var sAlloc = allocations.Where(a => a.SeasonId == season.Id).ToList();

            var pressedOlives = sAlloc.Sum(a => a.AllocatedOlivesKg);
            var olives = pressedOlives > 0m ? pressedOlives : sHarvests.Sum(h => h.EstimatedTotalKg ?? 0m);
            var grossOil = sAlloc.Sum(a => a.AllocatedGrossOilKg);
            var netOil = sAlloc.Sum(a => a.AllocatedNetOilKg);

            decimal? yield = pressedOlives > 0m
                ? Math.Round(grossOil / pressedOlives * 100m, 2, MidpointRounding.AwayFromZero)
                : null;

            var cash = sHarvests.Sum(h => h.LaborTotalCost ?? 0m)
                       + sAlloc.Sum(a => a.AllocatedCashFee)
                       + care.Where(c => c.SeasonId == season.Id).Sum(c => c.TotalCost)
                       + water.Where(w => w.SeasonId == season.Id && w.SourceType == WaterSourceType.Irrigation)
                              .Sum(w => w.Cost ?? 0m);

            var revenue = sales.Where(s => s.SeasonId == season.Id).Sum(s => s.SubtotalNet);

            decimal? change = previousNetOil is > 0m && netOil > 0m
                ? Math.Round((netOil - previousNetOil.Value) / previousNetOil.Value * 100m, 1, MidpointRounding.AwayFromZero)
                : null;

            points.Add(new SeasonTrendPointDto(
                season.Id,
                season.Name,
                season.StartYear,
                olives,
                netOil,
                yield,
                cash,
                revenue,
                change,
                false));

            if (netOil > 0m)
            {
                previousNetOil = netOil;
            }
        }

        var flagged = new bool[points.Count];
        var directions = new List<(int Index, int Sign)>();
        for (var i = 0; i < points.Count; i++)
        {
            var c = points[i].NetOilKgChangePercent;
            if (c.HasValue && Math.Abs(c.Value) >= SwingThresholdPercent)
            {
                directions.Add((i, c.Value > 0 ? 1 : -1));
            }
        }

        var patternDetected = false;
        for (var k = 1; k < directions.Count; k++)
        {
            if (directions[k].Sign != directions[k - 1].Sign &&
                directions[k].Index == directions[k - 1].Index + 1)
            {
                flagged[directions[k].Index] = true;
                flagged[directions[k - 1].Index] = true;
                patternDetected = true;
            }
        }

        var result = points
            .Select((p, i) => p with { AlternateBearingSwing = flagged[i] })
            .ToList();

        return new MultiSeasonTrendsDto(result, patternDetected);
    }
}
