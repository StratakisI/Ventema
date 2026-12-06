using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Seasons;

public record GetMySeasonsQuery : IRequest<IReadOnlyList<HarvestSeasonDto>>;

public class GetMySeasonsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetMySeasonsQuery, IReadOnlyList<HarvestSeasonDto>>
{
    public async Task<IReadOnlyList<HarvestSeasonDto>> Handle(
        GetMySeasonsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var sharedOwnerIds = await dbContext.Fields
            .AsNoTracking()
            .Where(f => f.Stakeholders.Any(s => s.UserId == userId))
            .Select(f => f.OwnerId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var seasons = await dbContext.HarvestSeasons
            .AsNoTracking()
            .Include(s => s.Owner)
            .Where(s => s.OwnerId == userId || sharedOwnerIds.Contains(s.OwnerId))
            .OrderByDescending(s => s.StartYear)
            .ThenByDescending(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return seasons
            .Select(s => new HarvestSeasonDto(
                s.Id,
                s.OwnerId,
                s.Owner.DisplayName,
                s.OwnerId == userId,
                s.Name,
                s.StartYear,
                s.EndYear,
                s.Status,
                s.Notes))
            .ToList();
    }
}

public record GetSeasonPlannerQuery(Guid SeasonId, bool IncludeWeather = true)
    : IRequest<IReadOnlyList<SeasonFieldPlanDto>>;

public class GetSeasonPlannerQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser,
    IWeatherForecastService weatherService)
    : IRequestHandler<GetSeasonPlannerQuery, IReadOnlyList<SeasonFieldPlanDto>>
{
    public async Task<IReadOnlyList<SeasonFieldPlanDto>> Handle(
        GetSeasonPlannerQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        var plans = await dbContext.SeasonFieldPlans
            .AsNoTracking()
            .Include(p => p.Field)
            .Where(p => p.SeasonId == request.SeasonId && accessibleFieldIds.Contains(p.FieldId))
            .OrderBy(p => p.PriorityOrder)
            .ThenBy(p => p.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (plans.Count == 0)
        {
            return [];
        }

        var harvestLogs = await dbContext.HarvestLogs
            .AsNoTracking()
            .Where(h => h.SeasonId == request.SeasonId && accessibleFieldIds.Contains(h.FieldId))
            .ToListAsync(cancellationToken);

        var logsByField = harvestLogs
            .GroupBy(h => h.FieldId)
            .ToDictionary(g => g.Key, g => g.ToList());

        var advisories = new Dictionary<Guid, (FieldWeatherAdvisoryLevel Level, string Code)>();

        if (request.IncludeWeather)
        {
            var weatherTasks = plans.Select(async plan =>
            {
                if (!plan.Field.PinLatitude.HasValue || !plan.Field.PinLongitude.HasValue)
                {
                    return (plan.FieldId, Level: FieldWeatherAdvisoryLevel.NoLocation, Code: "NO_GPS_LOCATION");
                }

                try
                {
                    var days = await weatherService.GetSevenDayForecastAsync(
                        plan.Field.PinLatitude.Value,
                        plan.Field.PinLongitude.Value,
                        cancellationToken);

                    var (lvl, code) = GetFieldWeatherQueryHandler.EvaluateFieldRainAccessAdvisory(plan.Field, days);
                    return (plan.FieldId, Level: lvl, Code: code);
                }
                catch
                {
                    return (plan.FieldId, Level: FieldWeatherAdvisoryLevel.Favorable, Code: "FORECAST_UNAVAILABLE");
                }
            });

            var results = await Task.WhenAll(weatherTasks);
            foreach (var r in results)
            {
                advisories[r.FieldId] = (r.Level, r.Code);
            }
        }

        var hasSaferAlternativeLater = plans.Any(p =>
            p.Status == FieldPlanStatus.Planned &&
            (p.Field.WetWeatherAccess == WetWeatherAccess.AllWeather ||
             p.Field.RoadAccessType == RoadAccessType.PavedRoad));

        return plans.Select(p =>
        {
            logsByField.TryGetValue(p.FieldId, out var fieldLogs);
            fieldLogs ??= [];

            var sacksCount = fieldLogs
                .Where(l => l.ContainerType == HarvestContainerType.Sack)
                .Sum(l => l.ContainerCount);

            var totalKg = fieldLogs.Sum(l => l.EstimatedTotalKg ?? 0m);
            var distinctDays = fieldLogs.Select(l => l.HarvestDate).Distinct().Count();

            var (lvl, code) = advisories.TryGetValue(p.FieldId, out var adv)
                ? adv
                : (FieldWeatherAdvisoryLevel.NoLocation, "NO_GPS_LOCATION");

            var suggestSwap =
                p.Status is FieldPlanStatus.Planned or FieldPlanStatus.InProgress &&
                lvl == FieldWeatherAdvisoryLevel.HighRainOrMudTrapRisk &&
                hasSaferAlternativeLater;

            return new SeasonFieldPlanDto(
                p.Id,
                p.SeasonId,
                p.FieldId,
                p.Field.Name,
                p.Field.AreaStremmata,
                p.Field.TotalTreeCount,
                p.PriorityOrder,
                p.PlannedStartDate,
                p.Status,
                p.EstimatedSacks,
                sacksCount,
                totalKg,
                distinctDays,
                p.Field.RoadAccessType,
                p.Field.WetWeatherAccess,
                p.Field.CanExitDuringRain,
                lvl,
                code,
                suggestSwap,
                p.Notes);
        }).ToList();
    }
}
