using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Harvests;

public record GetHarvestLogsQuery(Guid SeasonId, Guid? FieldId = null) : IRequest<SeasonHarvestOverviewDto>;

public class GetHarvestLogsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetHarvestLogsQuery, SeasonHarvestOverviewDto>
{
    public async Task<SeasonHarvestOverviewDto> Handle(
        GetHarvestLogsQuery request,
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

        IQueryable<HarvestLog> query = dbContext.HarvestLogs
            .AsNoTracking()
            .Include(h => h.Field)
            .Include(h => h.LoggedByUser)
            .Where(h => h.SeasonId == request.SeasonId && accessibleFieldIds.Contains(h.FieldId));

        if (request.FieldId.HasValue)
        {
            query = query.Where(h => h.FieldId == request.FieldId.Value);
        }

        var logs = await query
            .OrderByDescending(h => h.HarvestDate)
            .ThenByDescending(h => h.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var entryDtos = logs.Select(l => HarvestLogMapper.ToDto(l)).ToList();

        var byField = logs
            .GroupBy(l => new { l.FieldId, l.Field.Name })
            .Select(g => new FieldHarvestRollupDto(
                FieldId: g.Key.FieldId,
                FieldName: g.Key.Name,
                EntriesCount: g.Count(),
                DistinctDays: g.Select(x => x.HarvestDate).Distinct().Count(),
                TotalSacks: g.Where(x => x.ContainerType == HarvestContainerType.Sack).Sum(x => x.ContainerCount),
                TotalCrates: g.Where(x => x.ContainerType == HarvestContainerType.CrateBasket).Sum(x => x.ContainerCount),
                TotalTrailers: g.Where(x => x.ContainerType == HarvestContainerType.Trailer).Sum(x => x.ContainerCount),
                TotalEstimatedKg: g.Sum(x => x.EstimatedTotalKg ?? 0m),
                TotalPaidWorkerDays: g.Sum(x => x.PaidWorkerDays ?? 0m),
                TotalLaborCost: g.Sum(x => x.LaborTotalCost ?? 0m),
                TotalUnpaidFamilyDays: g.Sum(x => x.UnpaidFamilyWorkerDays ?? 0m)))
            .OrderByDescending(r => r.TotalEstimatedKg)
            .ThenBy(r => r.FieldName)
            .ToList();

        return new SeasonHarvestOverviewDto(
            SeasonId: request.SeasonId,
            TotalEstimatedKg: logs.Sum(x => x.EstimatedTotalKg ?? 0m),
            TotalSacks: logs.Where(x => x.ContainerType == HarvestContainerType.Sack).Sum(x => x.ContainerCount),
            TotalCrates: logs.Where(x => x.ContainerType == HarvestContainerType.CrateBasket).Sum(x => x.ContainerCount),
            TotalTrailers: logs.Where(x => x.ContainerType == HarvestContainerType.Trailer).Sum(x => x.ContainerCount),
            TotalPaidWorkerDays: logs.Sum(x => x.PaidWorkerDays ?? 0m),
            TotalLaborCost: logs.Sum(x => x.LaborTotalCost ?? 0m),
            DistinctHarvestDays: logs.Select(x => x.HarvestDate).Distinct().Count(),
            ByField: byField,
            Entries: entryDtos);
    }
}
