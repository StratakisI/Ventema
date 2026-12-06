using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Analytics;

public record ExpenseBreakdownDto(
    decimal HarvestLaborCost,
    decimal MillCashFees,
    decimal FertilizerCost,
    decimal PestAndWeedSprayCost,
    decimal TillageCost,
    decimal PruningAndOtherCost,
    decimal IrrigationCost,
    decimal RentCashCost,
    decimal TotalCashExpenses,
    decimal ImputedFamilyLaborCost,
    decimal TotalEconomicCost);

public record FieldSeasonAnalyticsDto(
    Guid FieldId,
    string FieldName,
    FieldOwnershipType OwnershipType,
    decimal RentOilPaidKg,
    decimal? AreaStremmata,
    int? TotalTrees,
    int? ProductiveTrees,
    decimal HarvestedOlivesKg,
    decimal SacksCount,
    int DistinctHarvestDays,
    decimal PaidWorkerDays,
    decimal UnpaidFamilyWorkerDays,
    decimal? HarvestPaceKgPerWorkerDay,
    decimal GrossOilKg,
    decimal NetOilKg,
    decimal NetOilLiters,
    decimal NetOilTins,
    decimal? ExtractionYieldPercent,
    decimal? BestAcidityPercent,
    decimal? OlivesKgPerTree,
    decimal? NetOilKgPerTree,
    decimal? NetOilKgPerProductiveTree,
    decimal? NetOilKgPerStremma,
    decimal IrrigatedCubicMeters,
    decimal RainfallMm,
    ExpenseBreakdownDto Expenses,
    decimal? CashBreakEvenPerKgOil,
    decimal? EconomicBreakEvenPerKgOil,
    int DataCompletenessPercent,
    IReadOnlyList<string> MissingHintCodes);

public record SeasonAnalyticsDashboardDto(
    Guid SeasonId,
    string SeasonName,
    decimal AssumedFamilyDailyWage,
    int OverallCompletenessPercent,
    IReadOnlyList<string> MissingHintCodes,
    decimal TotalHarvestedOlivesKg,
    decimal TotalGrossOilKg,
    decimal TotalNetOilKg,
    decimal TotalNetOilLiters,
    decimal TotalNetOilTins,
    decimal? OverallExtractionYieldPercent,
    decimal TotalOilSoldKg,
    decimal RemainingUnsoldOilKg,
    decimal TotalSalesRevenueNet,
    decimal TotalSalesVat,
    decimal TotalSalesRevenueGross,
    ExpenseBreakdownDto Expenses,
    decimal? OverallCashBreakEvenPerKgOil,
    decimal? OverallEconomicBreakEvenPerKgOil,
    decimal RealizedCashNetProfit,
    decimal RealizedEconomicNetProfit,
    IReadOnlyList<FieldSeasonAnalyticsDto> Fields);

public record SeasonTrendPointDto(
    Guid SeasonId,
    string SeasonName,
    int StartYear,
    decimal HarvestedOlivesKg,
    decimal NetOilKg,
    decimal? YieldPercent,
    decimal CashExpenses,
    decimal RevenueNet,
    decimal? NetOilKgChangePercent,
    bool AlternateBearingSwing);

public record MultiSeasonTrendsDto(
    IReadOnlyList<SeasonTrendPointDto> Seasons,
    bool AlternateBearingPatternDetected);

public record SettlementPartyDto(
    Guid? StakeholderId,
    Guid? UserId,
    string DisplayName,
    bool IsOwner,
    StakeholderRelationship RelationshipType,
    decimal OilSharePercent,
    decimal ExpenseSharePercent,
    decimal OilEntitlementKg,
    decimal OilEntitlementLiters,
    decimal OilEntitlementTins,
    decimal SalesRevenueShareNet,
    decimal ExpenseShareAmount,
    decimal NetPositionOnSoldOil);

public record FieldSettlementReportDto(
    Guid FieldId,
    string FieldName,
    Guid SeasonId,
    string SeasonName,
    decimal NetOilKg,
    decimal OilSoldKg,
    decimal SalesRevenueNet,
    decimal TotalCashExpenses,
    bool SharesAreComplete,
    IReadOnlyList<SettlementPartyDto> Parties);
