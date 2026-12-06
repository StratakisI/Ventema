using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Water;

public record GetSeasonWaterLogsQuery(Guid SeasonId, Guid? FieldId = null) : IRequest<SeasonWaterOverviewDto>;

public class GetSeasonWaterLogsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSeasonWaterLogsQuery, SeasonWaterOverviewDto>
{
    public async Task<SeasonWaterOverviewDto> Handle(
        GetSeasonWaterLogsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        if (request.FieldId.HasValue && !accessibleFieldIds.Contains(request.FieldId.Value))
        {
            throw new ForbiddenAccessException("You do not have access to this field.");
        }

        IQueryable<WaterLog> query = dbContext.WaterLogs
            .AsNoTracking()
            .Include(w => w.Field)
            .Where(w => w.SeasonId == request.SeasonId && accessibleFieldIds.Contains(w.FieldId));

        if (request.FieldId.HasValue)
        {
            query = query.Where(w => w.FieldId == request.FieldId.Value);
        }

        var logs = await query
            .OrderByDescending(w => w.Date)
            .ThenByDescending(w => w.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var irrigations = logs.Where(x => x.SourceType == WaterSourceType.Irrigation).ToList();
        var rains = logs.Where(x => x.SourceType == WaterSourceType.Rainfall).ToList();

        return new SeasonWaterOverviewDto(
            SeasonId: request.SeasonId,
            IrrigationEventsCount: irrigations.Count,
            TotalIrrigationHours: irrigations.Sum(x => x.DurationHours ?? 0m),
            TotalIrrigatedCubicMeters: irrigations.Sum(x => x.WaterVolumeCubicMeters ?? 0m),
            TotalIrrigationCost: irrigations.Sum(x => x.Cost ?? 0m),
            RainEventsCount: rains.Count,
            TotalRainfallMm: rains.Sum(x => x.RainfallMm ?? 0m),
            Entries: logs.Select(l => WaterLogMapper.ToDto(l)).ToList());
    }
}
