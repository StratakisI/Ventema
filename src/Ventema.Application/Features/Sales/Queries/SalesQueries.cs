using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Common;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Sales;

public record GetSeasonOilSalesQuery(Guid SeasonId, Guid? FieldId = null) : IRequest<SeasonSalesOverviewDto>;

public class GetSeasonOilSalesQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSeasonOilSalesQuery, SeasonSalesOverviewDto>
{
    public async Task<SeasonSalesOverviewDto> Handle(
        GetSeasonOilSalesQuery request,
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

        IQueryable<OilSale> salesQuery = dbContext.OilSales
            .AsNoTracking()
            .Include(s => s.Field)
            .Where(s => s.SeasonId == request.SeasonId);

        if (!isSeasonOwner)
        {
            salesQuery = salesQuery.Where(s => s.FieldId.HasValue && accessibleFieldIds.Contains(s.FieldId.Value));
        }

        if (request.FieldId.HasValue)
        {
            salesQuery = salesQuery.Where(s => s.FieldId == request.FieldId.Value);
        }

        var sales = await salesQuery
            .OrderByDescending(s => s.SaleDate)
            .ThenByDescending(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        decimal netOilProducedKg;
        if (request.FieldId.HasValue)
        {
            netOilProducedKg = await dbContext.MillBatchFields
                .AsNoTracking()
                .Where(a => a.FieldId == request.FieldId.Value && a.MillBatch.SeasonId == request.SeasonId)
                .SumAsync(a => a.AllocatedNetOilKg, cancellationToken);
        }
        else if (isSeasonOwner)
        {
            netOilProducedKg = await dbContext.MillBatches
                .AsNoTracking()
                .Where(b => b.SeasonId == request.SeasonId)
                .SumAsync(b => b.NetOilReceivedKg, cancellationToken);
        }
        else
        {
            netOilProducedKg = await dbContext.MillBatchFields
                .AsNoTracking()
                .Where(a => accessibleFieldIds.Contains(a.FieldId) && a.MillBatch.SeasonId == request.SeasonId)
                .SumAsync(a => a.AllocatedNetOilKg, cancellationToken);
        }

        var totalSoldKg = sales.Sum(s => s.QuantityOilKg);
        var totalRevNet = sales.Sum(s => s.SubtotalNet);
        var avgPrice = totalSoldKg > 0m
            ? Math.Round(totalRevNet / totalSoldKg, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var remainingKg = Math.Max(0m, Math.Round(netOilProducedKg - totalSoldKg, 2, MidpointRounding.AwayFromZero));

        return new SeasonSalesOverviewDto(
            SeasonId: request.SeasonId,
            TotalNetOilProducedKg: netOilProducedKg,
            TotalOilSoldKg: totalSoldKg,
            TotalOilSoldLiters: OliveUnits.OilKgToLiters(totalSoldKg),
            TotalOilSoldTins: OliveUnits.OilKgToTins(totalSoldKg),
            RemainingUnsoldOilKg: remainingKg,
            RemainingUnsoldOilTins: OliveUnits.OilKgToTins(remainingKg),
            WeightedAvgPricePerKgNet: avgPrice,
            TotalRevenueNet: totalRevNet,
            TotalVatCollected: sales.Sum(s => s.VatAmount),
            TotalRevenueGross: sales.Sum(s => s.TotalGross),
            Entries: sales.Select(s => OilSaleMapper.ToDto(s)).ToList());
    }
}
