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

        var stock = await SalesStockCalculator.ComputeSeasonStockAsync(
            dbContext,
            request.SeasonId,
            userId,
            isSeasonOwner,
            accessibleFieldIds,
            request.FieldId,
            excludeSaleId: null,
            cancellationToken);

        var totalSoldKg = sales.Sum(s => s.QuantityOilKg);
        var totalRevNet = sales.Sum(s => s.SubtotalNet);
        var avgPrice = totalSoldKg > 0m
            ? Math.Round(totalRevNet / totalSoldKg, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var remainingKg = Math.Max(0m, Math.Round(stock.TotalNetOilProducedKg - totalSoldKg, 2, MidpointRounding.AwayFromZero));

        return new SeasonSalesOverviewDto(
            SeasonId: request.SeasonId,
            TotalNetOilProducedKg: stock.TotalNetOilProducedKg,
            TotalOilSoldKg: totalSoldKg,
            TotalOilSoldLiters: OliveUnits.OilKgToLiters(totalSoldKg),
            TotalOilSoldTins: OliveUnits.OilKgToTins(totalSoldKg),
            RemainingUnsoldOilKg: remainingKg,
            RemainingUnsoldOilTins: OliveUnits.OilKgToTins(remainingKg),
            WeightedAvgPricePerKgNet: avgPrice,
            TotalRevenueNet: totalRevNet,
            TotalVatCollected: sales.Sum(s => s.VatAmount),
            TotalRevenueGross: sales.Sum(s => s.TotalGross),
            Entries: sales.Select(s => OilSaleMapper.ToDto(s)).ToList(),
            YourNetOilKg: stock.YourNetOilKg,
            YourRemainingUnsoldOilKg: stock.AvailableUnsoldOilKg,
            YourRemainingUnsoldOilTins: OliveUnits.OilKgToTins(stock.AvailableUnsoldOilKg),
            OilRentOwedKg: stock.OilRentOwedKg,
            OilRentDeliveredKg: stock.OilRentDeliveredKg,
            MisakaPartnerOilOwedKg: stock.MisakaPartnerOilOwedKg,
            MisakaPartnerOilDeliveredKg: stock.MisakaPartnerOilDeliveredKg,
            Obligations: stock.Obligations,
            Distributions: stock.Distributions);
    }
}

internal sealed record SeasonSalesStockSummary(
    decimal TotalNetOilProducedKg,
    decimal YourNetOilKg,
    decimal AvailableUnsoldOilKg,
    decimal OilRentOwedKg,
    decimal OilRentDeliveredKg,
    decimal MisakaPartnerOilOwedKg,
    decimal MisakaPartnerOilDeliveredKg,
    IReadOnlyList<FieldOilObligationDto> Obligations,
    IReadOnlyList<OilDistributionDto> Distributions);

internal static class SalesStockCalculator
{
    public static async Task<SeasonSalesStockSummary> ComputeSeasonStockAsync(
        IApplicationDbContext dbContext,
        Guid seasonId,
        Guid userId,
        bool isSeasonOwner,
        HashSet<Guid> accessibleFieldIds,
        Guid? scopeFieldId,
        Guid? excludeSaleId,
        CancellationToken cancellationToken)
    {
        var fieldsQuery = dbContext.Fields
            .AsNoTracking()
            .Include(f => f.Stakeholders)
            .Where(f => accessibleFieldIds.Contains(f.Id));

        if (scopeFieldId.HasValue)
        {
            fieldsQuery = fieldsQuery.Where(f => f.Id == scopeFieldId.Value);
        }

        var fields = await fieldsQuery.OrderBy(f => f.Name).ToListAsync(cancellationToken);
        var scopedFieldIds = fields.Select(f => f.Id).ToHashSet();

        var fieldAllocations = await dbContext.MillBatchFields
            .AsNoTracking()
            .Where(a => a.MillBatch.SeasonId == seasonId && scopedFieldIds.Contains(a.FieldId))
            .GroupBy(a => a.FieldId)
            .Select(g => new { FieldId = g.Key, NetOilKg = g.Sum(x => x.AllocatedNetOilKg) })
            .ToListAsync(cancellationToken);

        var netOilByField = fieldAllocations.ToDictionary(x => x.FieldId, x => x.NetOilKg);

        decimal totalNetOilProducedKg;
        if (scopeFieldId.HasValue)
        {
            totalNetOilProducedKg = netOilByField.GetValueOrDefault(scopeFieldId.Value, 0m);
        }
        else if (isSeasonOwner)
        {
            totalNetOilProducedKg = await dbContext.MillBatches
                .AsNoTracking()
                .Where(b => b.SeasonId == seasonId)
                .SumAsync(b => b.NetOilReceivedKg, cancellationToken);
        }
        else
        {
            totalNetOilProducedKg = netOilByField.Values.Sum();
        }

        var distributions = await dbContext.OilDistributions
            .AsNoTracking()
            .Include(d => d.Field)
            .Where(d => d.SeasonId == seasonId && scopedFieldIds.Contains(d.FieldId))
            .OrderByDescending(d => d.DeliveryDate)
            .ThenByDescending(d => d.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var yourNetOilKg = 0m;
        var oilRentOwedKg = 0m;
        var misakaPartnerOilOwedKg = 0m;
        var yourShareFactorByField = new Dictionary<Guid, decimal>();
        var obligations = new List<FieldOilObligationDto>();

        foreach (var field in fields)
        {
            var fieldNet = netOilByField.GetValueOrDefault(field.Id, 0m);
            if (field.OwnershipType == FieldOwnershipType.RentedOilPerTree)
            {
                var rentKg = field.TotalTreeCount is > 0 && field.RentOilKgPerTree is > 0m
                    ? Math.Round(field.TotalTreeCount.Value * field.RentOilKgPerTree.Value, 2, MidpointRounding.AwayFromZero)
                    : 0m;

                oilRentOwedKg += rentKg;
                yourNetOilKg += Math.Max(0m, Math.Round(fieldNet - rentKg, 2, MidpointRounding.AwayFromZero));
                yourShareFactorByField[field.Id] = 1m;

                if (rentKg > 0m)
                {
                    var delivered = Math.Round(
                        distributions.Where(d => d.FieldId == field.Id && d.DistributionType == OilDistributionType.OilRent)
                            .Sum(d => d.QuantityOilKg),
                        2, MidpointRounding.AwayFromZero);

                    obligations.Add(new FieldOilObligationDto(
                        FieldId: field.Id,
                        FieldName: field.Name,
                        OwnershipType: field.OwnershipType,
                        DistributionType: OilDistributionType.OilRent,
                        StakeholderId: null,
                        DefaultRecipientName: null,
                        OwedOilKg: rentKg,
                        DeliveredOilKg: delivered,
                        PendingOilKg: Math.Max(0m, Math.Round(rentKg - delivered, 2, MidpointRounding.AwayFromZero))));
                }
            }
            else if (field.OwnershipType == FieldOwnershipType.Misaka)
            {
                var yourPercent = field.OwnerId == userId
                    ? Math.Max(0m, 100m - field.Stakeholders.Sum(s => s.NetOilSharePercent))
                    : (field.Stakeholders.FirstOrDefault(s => s.UserId == userId)?.NetOilSharePercent ?? 0m);

                var yourFieldNet = Math.Round(fieldNet * (yourPercent / 100m), 2, MidpointRounding.AwayFromZero);
                var partnerOil = Math.Max(0m, Math.Round(fieldNet - yourFieldNet, 2, MidpointRounding.AwayFromZero));

                yourNetOilKg += yourFieldNet;
                misakaPartnerOilOwedKg += partnerOil;
                yourShareFactorByField[field.Id] = yourPercent / 100m;

                if (partnerOil > 0m)
                {
                    var defaultPartner = field.Stakeholders.FirstOrDefault(s => s.NetOilSharePercent > 0m);
                    var delivered = Math.Round(
                        distributions.Where(d => d.FieldId == field.Id && d.DistributionType == OilDistributionType.MisakaShare)
                            .Sum(d => d.QuantityOilKg),
                        2, MidpointRounding.AwayFromZero);

                    obligations.Add(new FieldOilObligationDto(
                        FieldId: field.Id,
                        FieldName: field.Name,
                        OwnershipType: field.OwnershipType,
                        DistributionType: OilDistributionType.MisakaShare,
                        StakeholderId: defaultPartner?.Id,
                        DefaultRecipientName: defaultPartner?.ExternalName,
                        OwedOilKg: partnerOil,
                        DeliveredOilKg: delivered,
                        PendingOilKg: Math.Max(0m, Math.Round(partnerOil - delivered, 2, MidpointRounding.AwayFromZero))));
                }
            }
            else
            {
                yourNetOilKg += fieldNet;
                yourShareFactorByField[field.Id] = 1m;
            }
        }

        if (!scopeFieldId.HasValue && isSeasonOwner)
        {
            var allocatedSum = netOilByField.Values.Sum();
            var unallocated = Math.Max(0m, totalNetOilProducedKg - allocatedSum);
            yourNetOilKg += unallocated;
        }

        yourNetOilKg = Math.Round(yourNetOilKg, 2, MidpointRounding.AwayFromZero);
        oilRentOwedKg = Math.Round(oilRentOwedKg, 2, MidpointRounding.AwayFromZero);
        misakaPartnerOilOwedKg = Math.Round(misakaPartnerOilOwedKg, 2, MidpointRounding.AwayFromZero);

        var salesForStockQuery = dbContext.OilSales
            .AsNoTracking()
            .Where(s => s.SeasonId == seasonId);

        if (excludeSaleId.HasValue)
        {
            salesForStockQuery = salesForStockQuery.Where(s => s.Id != excludeSaleId.Value);
        }

        if (scopeFieldId.HasValue)
        {
            salesForStockQuery = salesForStockQuery.Where(s => s.FieldId == scopeFieldId.Value);
        }
        else if (!isSeasonOwner)
        {
            salesForStockQuery = salesForStockQuery.Where(s => s.FieldId.HasValue && accessibleFieldIds.Contains(s.FieldId.Value));
        }

        var salesForStock = await salesForStockQuery
            .Select(s => new { s.FieldId, s.QuantityOilKg })
            .ToListAsync(cancellationToken);

        var yourSoldKg = 0m;
        foreach (var sale in salesForStock)
        {
            if (scopeFieldId.HasValue)
            {
                // When checking a specific field's remaining sellable oil, compare directly against yourNetOilKg for that field
                // unless it's a Misaka field where sales are attributed proportionally.
                var factor = sale.FieldId.HasValue && yourShareFactorByField.TryGetValue(sale.FieldId.Value, out var f)
                    ? f
                    : 1m;
                yourSoldKg += sale.QuantityOilKg * factor;
            }
            else
            {
                var factor = sale.FieldId.HasValue && yourShareFactorByField.TryGetValue(sale.FieldId.Value, out var f)
                    ? f
                    : 1m;
                yourSoldKg += sale.QuantityOilKg * factor;
            }
        }

        yourSoldKg = Math.Round(yourSoldKg, 2, MidpointRounding.AwayFromZero);
        var availableUnsoldOilKg = Math.Max(0m, Math.Round(yourNetOilKg - yourSoldKg, 2, MidpointRounding.AwayFromZero));

        var oilRentDeliveredKg = Math.Round(
            distributions.Where(d => d.DistributionType == OilDistributionType.OilRent).Sum(d => d.QuantityOilKg),
            2, MidpointRounding.AwayFromZero);
        var misakaDeliveredKg = Math.Round(
            distributions.Where(d => d.DistributionType == OilDistributionType.MisakaShare).Sum(d => d.QuantityOilKg),
            2, MidpointRounding.AwayFromZero);

        return new SeasonSalesStockSummary(
            TotalNetOilProducedKg: totalNetOilProducedKg,
            YourNetOilKg: yourNetOilKg,
            AvailableUnsoldOilKg: availableUnsoldOilKg,
            OilRentOwedKg: oilRentOwedKg,
            OilRentDeliveredKg: oilRentDeliveredKg,
            MisakaPartnerOilOwedKg: misakaPartnerOilOwedKg,
            MisakaPartnerOilDeliveredKg: misakaDeliveredKg,
            Obligations: obligations,
            Distributions: distributions.Select(d => OilDistributionMapper.ToDto(d)).ToList());
    }
}
