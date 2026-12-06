using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Common;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Analytics;

public record GetSeasonAnalyticsQuery(
    Guid SeasonId,
    decimal AssumedFamilyDailyWage = 50m) : IRequest<SeasonAnalyticsDashboardDto>;

public class GetSeasonAnalyticsQueryHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<GetSeasonAnalyticsQuery, SeasonAnalyticsDashboardDto>
{
    public async Task<SeasonAnalyticsDashboardDto> Handle(
        GetSeasonAnalyticsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (season, isSeasonOwner) = await SeasonAccessEvaluator.LoadAccessibleSeasonAsync(
            dbContext, request.SeasonId, userId, asTracking: false, cancellationToken);

        var accessibleFieldIds = await SeasonAccessEvaluator.GetAccessibleFieldIdsAsync(
            dbContext, userId, FieldAccessRole.Viewer, cancellationToken);

        var fields = await dbContext.Fields
            .AsNoTracking()
            .Include(f => f.TreeGroups)
            .Where(f => accessibleFieldIds.Contains(f.Id) &&
                        (f.OwnerId == season.OwnerId || f.OwnerId == userId))
            .OrderBy(f => f.Name)
            .ToListAsync(cancellationToken);

        var fieldIds = fields.Select(f => f.Id).ToHashSet();

        var harvestLogs = await dbContext.HarvestLogs
            .AsNoTracking()
            .Where(h => h.SeasonId == season.Id && fieldIds.Contains(h.FieldId))
            .ToListAsync(cancellationToken);

        var millBatches = await dbContext.MillBatches
            .AsNoTracking()
            .Include(b => b.FieldAllocations)
            .Where(b => b.SeasonId == season.Id &&
                        (isSeasonOwner || b.FieldAllocations.Any(a => fieldIds.Contains(a.FieldId))))
            .ToListAsync(cancellationToken);

        var careLogs = await dbContext.FieldCareLogs
            .AsNoTracking()
            .Where(c => c.SeasonId == season.Id && fieldIds.Contains(c.FieldId))
            .ToListAsync(cancellationToken);

        var waterLogs = await dbContext.WaterLogs
            .AsNoTracking()
            .Where(w => w.SeasonId == season.Id && fieldIds.Contains(w.FieldId))
            .ToListAsync(cancellationToken);

        var sales = await dbContext.OilSales
            .AsNoTracking()
            .Where(s => s.SeasonId == season.Id &&
                        (isSeasonOwner || (s.FieldId.HasValue && fieldIds.Contains(s.FieldId.Value))))
            .ToListAsync(cancellationToken);

        var wage = Math.Max(0m, request.AssumedFamilyDailyWage);
        var fieldDtos = fields.Select(f => BuildFieldAnalytics(
            f,
            harvestLogs.Where(h => h.FieldId == f.Id).ToList(),
            millBatches,
            careLogs.Where(c => c.FieldId == f.Id).ToList(),
            waterLogs.Where(w => w.FieldId == f.Id).ToList(),
            sales.Where(s => s.FieldId == f.Id).ToList(),
            wage)).ToList();

        var totalHarvestEstKg = harvestLogs.Sum(h => h.EstimatedTotalKg ?? 0m);
        var totalMillOlivesKg = isSeasonOwner
            ? millBatches.Sum(b => b.OlivesWeightKg)
            : millBatches.SelectMany(b => b.FieldAllocations).Where(a => fieldIds.Contains(a.FieldId)).Sum(a => a.AllocatedOlivesKg);

        var effectiveOlivesKg = totalMillOlivesKg > 0m ? totalMillOlivesKg : totalHarvestEstKg;

        var totalGrossOilKg = isSeasonOwner
            ? millBatches.Sum(b => b.OilProducedKg)
            : millBatches.SelectMany(b => b.FieldAllocations).Where(a => fieldIds.Contains(a.FieldId)).Sum(a => a.AllocatedGrossOilKg);

        var totalNetOilKg = isSeasonOwner
            ? millBatches.Sum(b => b.NetOilReceivedKg)
            : millBatches.SelectMany(b => b.FieldAllocations).Where(a => fieldIds.Contains(a.FieldId)).Sum(a => a.AllocatedNetOilKg);

        var totalMillCash = isSeasonOwner
            ? millBatches.Sum(b => b.MillCashFeeTotal)
            : millBatches.SelectMany(b => b.FieldAllocations).Where(a => fieldIds.Contains(a.FieldId)).Sum(a => a.AllocatedCashFee);

        decimal? overallYield = totalMillOlivesKg > 0m
            ? Math.Round(totalGrossOilKg / totalMillOlivesKg * 100m, 2, MidpointRounding.AwayFromZero)
            : null;

        var totalRentCash = fields
            .Where(f => f.OwnershipType == FieldOwnershipType.RentedCash)
            .Sum(f => f.AnnualRentCash ?? 0m);

        var overallExpenses = BuildExpenseBreakdown(
            harvestLogs,
            totalMillCash,
            careLogs,
            waterLogs,
            totalRentCash,
            wage);

        decimal? cashBreakEven = totalNetOilKg > 0m
            ? Math.Round(overallExpenses.TotalCashExpenses / totalNetOilKg, 2, MidpointRounding.AwayFromZero)
            : null;

        decimal? econBreakEven = totalNetOilKg > 0m
            ? Math.Round(overallExpenses.TotalEconomicCost / totalNetOilKg, 2, MidpointRounding.AwayFromZero)
            : null;

        var totalSoldKg = sales.Sum(s => s.QuantityOilKg);
        var remainingOilKg = Math.Max(0m, Math.Round(totalNetOilKg - totalSoldKg, 2, MidpointRounding.AwayFromZero));
        var revNet = sales.Sum(s => s.SubtotalNet);
        var revVat = sales.Sum(s => s.VatAmount);
        var revGross = sales.Sum(s => s.TotalGross);

        var (seasonCompleteness, seasonHints) = EvaluateCompleteness(
            hasDimensions: fields.Count > 0 && fields.All(f => f.AreaStremmata.HasValue && f.TotalTreeCount.HasValue),
            hasHarvests: harvestLogs.Count > 0,
            hasMill: millBatches.Count > 0,
            hasCare: careLogs.Count > 0,
            hasWater: waterLogs.Count > 0,
            hasSales: sales.Count > 0);

        return new SeasonAnalyticsDashboardDto(
            SeasonId: season.Id,
            SeasonName: season.Name,
            AssumedFamilyDailyWage: wage,
            OverallCompletenessPercent: seasonCompleteness,
            MissingHintCodes: seasonHints,
            TotalHarvestedOlivesKg: effectiveOlivesKg,
            TotalGrossOilKg: totalGrossOilKg,
            TotalNetOilKg: totalNetOilKg,
            TotalNetOilLiters: OliveUnits.OilKgToLiters(totalNetOilKg),
            TotalNetOilTins: OliveUnits.OilKgToTins(totalNetOilKg),
            OverallExtractionYieldPercent: overallYield,
            TotalOilSoldKg: totalSoldKg,
            RemainingUnsoldOilKg: remainingOilKg,
            TotalSalesRevenueNet: revNet,
            TotalSalesVat: revVat,
            TotalSalesRevenueGross: revGross,
            Expenses: overallExpenses,
            OverallCashBreakEvenPerKgOil: cashBreakEven,
            OverallEconomicBreakEvenPerKgOil: econBreakEven,
            RealizedCashNetProfit: revNet - overallExpenses.TotalCashExpenses,
            RealizedEconomicNetProfit: revNet - overallExpenses.TotalEconomicCost,
            Fields: fieldDtos);
    }

    private static FieldSeasonAnalyticsDto BuildFieldAnalytics(
        Field field,
        IReadOnlyList<HarvestLog> fieldHarvests,
        IReadOnlyList<MillBatch> allBatches,
        IReadOnlyList<FieldCareLog> fieldCare,
        IReadOnlyList<WaterLog> fieldWater,
        IReadOnlyList<OilSale> fieldSales,
        decimal assumedFamilyDailyWage)
    {
        var allocations = allBatches
            .SelectMany(b => b.FieldAllocations.Select(a => (Batch: b, Alloc: a)))
            .Where(x => x.Alloc.FieldId == field.Id)
            .ToList();

        var estHarvestKg = fieldHarvests.Sum(h => h.EstimatedTotalKg ?? 0m);
        var pressedOlivesKg = allocations.Sum(x => x.Alloc.AllocatedOlivesKg);
        var effectiveOlivesKg = pressedOlivesKg > 0m ? pressedOlivesKg : estHarvestKg;

        var grossOilKg = allocations.Sum(x => x.Alloc.AllocatedGrossOilKg);
        var netOilKg = allocations.Sum(x => x.Alloc.AllocatedNetOilKg);
        var allocMillCash = allocations.Sum(x => x.Alloc.AllocatedCashFee);

        decimal? yieldPct = pressedOlivesKg > 0m
            ? Math.Round(grossOilKg / pressedOlivesKg * 100m, 2, MidpointRounding.AwayFromZero)
            : null;

        var acidities = allocations
            .Where(x => x.Batch.AcidityPercent.HasValue)
            .Select(x => x.Batch.AcidityPercent!.Value)
            .ToList();
        decimal? bestAcidity = acidities.Count > 0 ? acidities.Min() : null;

        int? productiveTrees = field.TotalTreeCount;
        if (field.TreeGroups.Count > 0)
        {
            var matureCount = field.TreeGroups
                .Where(g => g.AgeBracket != TreeAgeBracket.YoungUnder10)
                .Sum(g => g.TreeCount);
            productiveTrees = matureCount > 0 ? matureCount : field.TotalTreeCount;
        }

        var paidDays = fieldHarvests.Sum(h => h.PaidWorkerDays ?? 0m);
        var unpaidDays = fieldHarvests.Sum(h => h.UnpaidFamilyWorkerDays ?? 0m);
        var totalWorkerDays = paidDays + unpaidDays;
        decimal? harvestPace = totalWorkerDays > 0m && effectiveOlivesKg > 0m
            ? Math.Round(effectiveOlivesKg / totalWorkerDays, 1, MidpointRounding.AwayFromZero)
            : null;

        decimal? olivesPerTree = field.TotalTreeCount is > 0 && effectiveOlivesKg > 0m
            ? Math.Round(effectiveOlivesKg / field.TotalTreeCount.Value, 2, MidpointRounding.AwayFromZero)
            : null;

        decimal? oilPerTree = field.TotalTreeCount is > 0 && netOilKg > 0m
            ? Math.Round(netOilKg / field.TotalTreeCount.Value, 2, MidpointRounding.AwayFromZero)
            : null;

        decimal? oilPerProductiveTree = productiveTrees is > 0 && netOilKg > 0m
            ? Math.Round(netOilKg / productiveTrees.Value, 2, MidpointRounding.AwayFromZero)
            : null;

        decimal? oilPerStremma = field.AreaStremmata is > 0m && netOilKg > 0m
            ? Math.Round(netOilKg / field.AreaStremmata.Value, 2, MidpointRounding.AwayFromZero)
            : null;

        var fieldRentCash = field.OwnershipType == FieldOwnershipType.RentedCash
            ? (field.AnnualRentCash ?? 0m)
            : 0m;

        var rentOilPaidKg = field.OwnershipType == FieldOwnershipType.RentedOilPerTree &&
                            field.TotalTreeCount is > 0 &&
                            field.RentOilKgPerTree is > 0m
            ? Math.Round(field.TotalTreeCount.Value * field.RentOilKgPerTree.Value, 2, MidpointRounding.AwayFromZero)
            : 0m;

        var expenses = BuildExpenseBreakdown(fieldHarvests, allocMillCash, fieldCare, fieldWater, fieldRentCash, assumedFamilyDailyWage);

        decimal? cashBreakEven = netOilKg > 0m
            ? Math.Round(expenses.TotalCashExpenses / netOilKg, 2, MidpointRounding.AwayFromZero)
            : null;

        decimal? econBreakEven = netOilKg > 0m
            ? Math.Round(expenses.TotalEconomicCost / netOilKg, 2, MidpointRounding.AwayFromZero)
            : null;

        var (completeness, hints) = EvaluateCompleteness(
            hasDimensions: field.AreaStremmata.HasValue && field.TotalTreeCount.HasValue,
            hasHarvests: fieldHarvests.Count > 0,
            hasMill: allocations.Count > 0,
            hasCare: fieldCare.Count > 0,
            hasWater: fieldWater.Count > 0,
            hasSales: fieldSales.Count > 0);

        return new FieldSeasonAnalyticsDto(
            FieldId: field.Id,
            FieldName: field.Name,
            OwnershipType: field.OwnershipType,
            RentOilPaidKg: rentOilPaidKg,
            AreaStremmata: field.AreaStremmata,
            TotalTrees: field.TotalTreeCount,
            ProductiveTrees: productiveTrees,
            HarvestedOlivesKg: effectiveOlivesKg,
            SacksCount: fieldHarvests.Where(h => h.ContainerType == HarvestContainerType.Sack).Sum(h => h.ContainerCount),
            DistinctHarvestDays: fieldHarvests.Select(h => h.HarvestDate).Distinct().Count(),
            PaidWorkerDays: paidDays,
            UnpaidFamilyWorkerDays: unpaidDays,
            HarvestPaceKgPerWorkerDay: harvestPace,
            GrossOilKg: grossOilKg,
            NetOilKg: netOilKg,
            NetOilLiters: OliveUnits.OilKgToLiters(netOilKg),
            NetOilTins: OliveUnits.OilKgToTins(netOilKg),
            ExtractionYieldPercent: yieldPct,
            BestAcidityPercent: bestAcidity,
            OlivesKgPerTree: olivesPerTree,
            NetOilKgPerTree: oilPerTree,
            NetOilKgPerProductiveTree: oilPerProductiveTree,
            NetOilKgPerStremma: oilPerStremma,
            IrrigatedCubicMeters: fieldWater.Where(w => w.SourceType == WaterSourceType.Irrigation).Sum(w => w.WaterVolumeCubicMeters ?? 0m),
            RainfallMm: fieldWater.Where(w => w.SourceType == WaterSourceType.Rainfall).Sum(w => w.RainfallMm ?? 0m),
            Expenses: expenses,
            CashBreakEvenPerKgOil: cashBreakEven,
            EconomicBreakEvenPerKgOil: econBreakEven,
            DataCompletenessPercent: completeness,
            MissingHintCodes: hints);
    }

    private static ExpenseBreakdownDto BuildExpenseBreakdown(
        IReadOnlyList<HarvestLog> harvests,
        decimal millCashFees,
        IReadOnlyList<FieldCareLog> careLogs,
        IReadOnlyList<WaterLog> waterLogs,
        decimal rentCashCost,
        decimal assumedFamilyDailyWage)
    {
        var harvestLabor = harvests.Sum(h => h.LaborTotalCost ?? 0m);
        var fertilizer = careLogs.Where(c => c.Category == CareCategory.Fertilizer).Sum(c => c.TotalCost);
        var sprays = careLogs.Where(c => c.Category is CareCategory.PestSpray or CareCategory.WeedSpray).Sum(c => c.TotalCost);
        var tillage = careLogs.Where(c => c.Category == CareCategory.MechanicalTillage).Sum(c => c.TotalCost);
        var pruningOther = careLogs.Where(c => c.Category is CareCategory.Pruning or CareCategory.OtherExpense).Sum(c => c.TotalCost);
        var irrigationCost = waterLogs.Where(w => w.SourceType == WaterSourceType.Irrigation).Sum(w => w.Cost ?? 0m);

        var totalCash = harvestLabor + millCashFees + fertilizer + sprays + tillage + pruningOther + irrigationCost + rentCashCost;

        var unpaidFamilyDays = harvests.Sum(h => h.UnpaidFamilyWorkerDays ?? 0m);
        var imputedFamily = Math.Round(unpaidFamilyDays * assumedFamilyDailyWage, 2, MidpointRounding.AwayFromZero);

        return new ExpenseBreakdownDto(
            HarvestLaborCost: harvestLabor,
            MillCashFees: millCashFees,
            FertilizerCost: fertilizer,
            PestAndWeedSprayCost: sprays,
            TillageCost: tillage,
            PruningAndOtherCost: pruningOther,
            IrrigationCost: irrigationCost,
            RentCashCost: rentCashCost,
            TotalCashExpenses: totalCash,
            ImputedFamilyLaborCost: imputedFamily,
            TotalEconomicCost: totalCash + imputedFamily);
    }

    private static (int ScorePercent, IReadOnlyList<string> MissingHints) EvaluateCompleteness(
        bool hasDimensions,
        bool hasHarvests,
        bool hasMill,
        bool hasCare,
        bool hasWater,
        bool hasSales)
    {
        var score = 0;
        var hints = new List<string>();

        if (hasDimensions) score += 20;
        else hints.Add("ADD_AREA_OR_TREES");

        if (hasHarvests) score += 25;
        else hints.Add("ADD_HARVEST_LOGS");

        if (hasMill) score += 25;
        else hints.Add("ADD_MILL_BATCH");

        if (hasCare) score += 10;
        else hints.Add("ADD_CARE_LOGS");

        if (hasWater) score += 10;
        else hints.Add("ADD_WATER_LOGS");

        if (hasSales) score += 10;
        else hints.Add("ADD_OIL_SALES");

        return (score, hints);
    }
}
