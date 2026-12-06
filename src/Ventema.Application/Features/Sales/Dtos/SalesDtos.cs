using Ventema.Domain.Common;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Sales;

public record OilSaleDto(
    Guid Id,
    Guid SeasonId,
    Guid? FieldId,
    string? FieldName,
    DateOnly SaleDate,
    OilBuyerType BuyerType,
    string? BuyerName,
    decimal QuantityOilKg,
    decimal QuantityOilLiters,
    decimal QuantityOilTins,
    decimal PricePerKgNet,
    decimal SubtotalNet,
    bool IncludesVat,
    decimal VatRate,
    decimal VatAmount,
    decimal TotalGross,
    string? Notes);

public record SeasonSalesOverviewDto(
    Guid SeasonId,
    decimal TotalNetOilProducedKg,
    decimal TotalOilSoldKg,
    decimal TotalOilSoldLiters,
    decimal TotalOilSoldTins,
    decimal RemainingUnsoldOilKg,
    decimal RemainingUnsoldOilTins,
    decimal WeightedAvgPricePerKgNet,
    decimal TotalRevenueNet,
    decimal TotalVatCollected,
    decimal TotalRevenueGross,
    IReadOnlyList<OilSaleDto> Entries);

public record UpsertOilSalePayload(
    DateOnly SaleDate,
    decimal QuantityOilKg,
    decimal PricePerKgNet,
    OilBuyerType BuyerType = OilBuyerType.Wholesale,
    string? BuyerName = null,
    Guid? FieldId = null,
    bool IncludesVat = false,
    decimal? VatRate = null,
    string? Notes = null);

public static class OilSaleMapper
{
    public static OilSaleDto ToDto(OilSale s, string? fieldNameOverride = null) =>
        new(
            s.Id,
            s.SeasonId,
            s.FieldId,
            fieldNameOverride ?? s.Field?.Name,
            s.SaleDate,
            s.BuyerType,
            s.BuyerName,
            s.QuantityOilKg,
            OliveUnits.OilKgToLiters(s.QuantityOilKg),
            OliveUnits.OilKgToTins(s.QuantityOilKg),
            s.PricePerKgNet,
            s.SubtotalNet,
            s.IncludesVat,
            s.VatRate,
            s.VatAmount,
            s.TotalGross,
            s.Notes);

    public static void ApplyPayload(OilSale entity, UpsertOilSalePayload data, UserProfile userProfile)
    {
        var resolvedVatRate = data.IncludesVat
            ? (data.VatRate ?? userProfile.GetSuggestedVatRate())
            : 0m;

        entity.FieldId = data.FieldId;
        entity.SaleDate = data.SaleDate;
        entity.BuyerType = data.BuyerType;
        entity.BuyerName = string.IsNullOrWhiteSpace(data.BuyerName) ? null : data.BuyerName.Trim();
        entity.QuantityOilKg = Math.Round(data.QuantityOilKg, 2, MidpointRounding.AwayFromZero);
        entity.PricePerKgNet = Math.Round(data.PricePerKgNet, 3, MidpointRounding.AwayFromZero);
        entity.IncludesVat = data.IncludesVat;
        entity.VatRate = Math.Round(resolvedVatRate, 2, MidpointRounding.AwayFromZero);
        entity.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();

        entity.RecalculateAmounts();
    }
}
