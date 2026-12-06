using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Care;

public record GetSeasonCareLogsQuery(Guid SeasonId, Guid? FieldId = null) : IRequest<SeasonCareOverviewDto>;

public class GetSeasonCareLogsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSeasonCareLogsQuery, SeasonCareOverviewDto>
{
    public async Task<SeasonCareOverviewDto> Handle(
        GetSeasonCareLogsQuery request,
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

        IQueryable<FieldCareLog> query = dbContext.FieldCareLogs
            .AsNoTracking()
            .Include(c => c.Field)
            .Where(c => c.SeasonId == request.SeasonId && accessibleFieldIds.Contains(c.FieldId));

        if (request.FieldId.HasValue)
        {
            query = query.Where(c => c.FieldId == request.FieldId.Value);
        }

        var logs = await query
            .OrderByDescending(c => c.PerformedAt)
            .ThenByDescending(c => c.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var byField = logs
            .GroupBy(l => new { l.FieldId, l.Field.Name })
            .Select(g => new FieldCareCostRollupDto(
                g.Key.FieldId,
                g.Key.Name,
                g.Count(),
                g.Sum(x => x.NetCost),
                g.Sum(x => x.VatAmount),
                g.Sum(x => x.TotalCost)))
            .OrderByDescending(x => x.TotalGrossCost)
            .ToList();

        return new SeasonCareOverviewDto(
            SeasonId: request.SeasonId,
            TotalNetCost: logs.Sum(x => x.NetCost),
            TotalVatAmount: logs.Sum(x => x.VatAmount),
            TotalGrossCost: logs.Sum(x => x.TotalCost),
            FertilizerTotalCost: logs.Where(x => x.Category == CareCategory.Fertilizer).Sum(x => x.TotalCost),
            PestSprayTotalCost: logs.Where(x => x.Category == CareCategory.PestSpray).Sum(x => x.TotalCost),
            TillageTotalCost: logs.Where(x => x.Category == CareCategory.MechanicalTillage).Sum(x => x.TotalCost),
            WeedSprayTotalCost: logs.Where(x => x.Category == CareCategory.WeedSpray).Sum(x => x.TotalCost),
            PruningTotalCost: logs.Where(x => x.Category == CareCategory.Pruning).Sum(x => x.TotalCost),
            OtherTotalCost: logs.Where(x => x.Category == CareCategory.OtherExpense).Sum(x => x.TotalCost),
            ByField: byField,
            Entries: logs.Select(l => FieldCareMapper.ToDto(l)).ToList());
    }
}
