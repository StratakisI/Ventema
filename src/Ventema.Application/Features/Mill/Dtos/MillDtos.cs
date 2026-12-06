using Ventema.Domain.Common;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Mill;

public record SeasonMillDto(
    Guid Id,
    Guid SeasonId,
    string Name,
    string? Location,
    MillPaymentMethod DefaultPaymentMethod,
    decimal? DefaultRetainedPercent,
    decimal? DefaultCashRatePerKgOlives,
    decimal DefaultCashVatRate,
    ExtractionTemperatureClass DefaultExtractionTempClass,
    string? Notes);

public record UpsertSeasonMillPayload(
    string Name,
    string? Location = null,
    MillPaymentMethod DefaultPaymentMethod = MillPaymentMethod.OilRetention,
    decimal? DefaultRetainedPercent = 10m,
    decimal? DefaultCashRatePerKgOlives = null,
    decimal DefaultCashVatRate = 13m,
    ExtractionTemperatureClass DefaultExtractionTempClass = ExtractionTemperatureClass.ColdExtraction,
    string? Notes = null);

public record MillBatchFieldDto(
    Guid Id,
    Guid FieldId,
    string FieldName,
    decimal SharePercent,
    decimal AllocatedOlivesKg,
    decimal AllocatedGrossOilKg,
    decimal AllocatedNetOilKg,
    decimal AllocatedNetOilLiters,
    decimal AllocatedNetOilTins,
    decimal AllocatedCashFee);

public record MillBatchDto(
    Guid Id,
    Guid SeasonId,
    Guid? SeasonMillId,
    DateOnly MillDate,
    string? MillName,
    decimal OlivesWeightKg,
    decimal OilProducedKg,
    decimal OilProducedLiters,
    decimal OilProducedTins,
    decimal YieldPercent,
    MillPaymentMethod PaymentMethod,
    decimal MillRetainedOilKg,
    decimal? MillRetainedPercent,
    decimal MillCashFeeNet,
    decimal MillCashVatAmount,
    decimal MillCashFeeTotal,
    decimal NetOilReceivedKg,
    decimal NetOilReceivedLiters,
    decimal NetOilReceivedTins,
    OilQualityGrade QualityGrade,
    decimal? AcidityPercent,
    ExtractionTemperatureClass ExtractionTempClass,
    decimal? ExtractionTempCelsius,
    MillAllocationMode AllocationMode,
    string? Notes,
    IReadOnlyList<MillBatchFieldDto> Allocations);

public record SeasonMillOverviewDto(
    Guid SeasonId,
    decimal TotalOlivesPressedKg,
    decimal TotalGrossOilKg,
    decimal TotalNetOilKg,
    decimal TotalNetOilLiters,
    decimal TotalNetOilTins,
    decimal AverageYieldPercent,
    decimal TotalMillRetainedOilKg,
    decimal TotalMillCashFees,
    IReadOnlyList<MillBatchDto> Batches);

public record MillFieldAllocationInput(
    Guid FieldId,
    decimal? CustomSharePercent = null);

public record UpsertMillBatchPayload(
    DateOnly MillDate,
    string? MillName,
    decimal OlivesWeightKg,
    decimal OilProducedKg,
    MillPaymentMethod PaymentMethod = MillPaymentMethod.OilRetention,
    decimal MillRetainedOilKg = 0m,
    decimal? MillRetainedPercent = null,
    decimal MillCashFeeNet = 0m,
    decimal MillCashVatAmount = 0m,
    OilQualityGrade QualityGrade = OilQualityGrade.ExtraVirgin,
    decimal? AcidityPercent = null,
    ExtractionTemperatureClass ExtractionTempClass = ExtractionTemperatureClass.ColdExtraction,
    decimal? ExtractionTempCelsius = null,
    MillAllocationMode AllocationMode = MillAllocationMode.SingleField,
    IReadOnlyList<MillFieldAllocationInput>? FieldAllocations = null,
    string? Notes = null,
    Guid? SeasonMillId = null);

public static class SeasonMillMapper
{
    public static SeasonMillDto ToDto(SeasonMill m) =>
        new(
            m.Id,
            m.SeasonId,
            m.Name,
            m.Location,
            m.DefaultPaymentMethod,
            m.DefaultRetainedPercent,
            m.DefaultCashRatePerKgOlives,
            m.DefaultCashVatRate,
            m.DefaultExtractionTempClass,
            m.Notes);
}

public static class MillBatchMapper
{
    public static MillBatchDto ToDto(MillBatch b, IReadOnlyDictionary<Guid, string>? fieldNames = null) =>
        new(
            b.Id,
            b.SeasonId,
            b.SeasonMillId,
            b.MillDate,
            b.SeasonMill?.Name ?? b.MillName,
            b.OlivesWeightKg,
            b.OilProducedKg,
            OliveUnits.OilKgToLiters(b.OilProducedKg),
            OliveUnits.OilKgToTins(b.OilProducedKg),
            b.YieldPercent,
            b.PaymentMethod,
            b.MillRetainedOilKg,
            b.MillRetainedPercent,
            b.MillCashFeeNet,
            b.MillCashVatAmount,
            b.MillCashFeeTotal,
            b.NetOilReceivedKg,
            OliveUnits.OilKgToLiters(b.NetOilReceivedKg),
            OliveUnits.OilKgToTins(b.NetOilReceivedKg),
            b.QualityGrade,
            b.AcidityPercent,
            b.ExtractionTempClass,
            b.ExtractionTempCelsius,
            b.AllocationMode,
            b.Notes,
            b.FieldAllocations
                .OrderByDescending(a => a.SharePercent)
                .Select(a => new MillBatchFieldDto(
                    a.Id,
                    a.FieldId,
                    fieldNames != null && fieldNames.TryGetValue(a.FieldId, out var fn)
                        ? fn
                        : (a.Field?.Name ?? string.Empty),
                    a.SharePercent,
                    a.AllocatedOlivesKg,
                    a.AllocatedGrossOilKg,
                    a.AllocatedNetOilKg,
                    OliveUnits.OilKgToLiters(a.AllocatedNetOilKg),
                    OliveUnits.OilKgToTins(a.AllocatedNetOilKg),
                    a.AllocatedCashFee))
                .ToList());
}
