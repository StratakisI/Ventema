using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Care;

public record FieldCareLogDto(
    Guid Id,
    Guid SeasonId,
    Guid FieldId,
    string FieldName,
    CareCategory Category,
    TillageSubType TillageSubType,
    DateOnly PerformedAt,
    string? ProductName,
    string? TargetPestOrPurpose,
    decimal? QuantityApplied,
    string? QuantityUnit,
    decimal? LaborDays,
    decimal NetCost,
    decimal VatRate,
    decimal VatAmount,
    decimal TotalCost,
    string? Notes);

public record FieldCareCostRollupDto(
    Guid FieldId,
    string FieldName,
    int EntriesCount,
    decimal TotalNetCost,
    decimal TotalVatAmount,
    decimal TotalGrossCost);

public record SeasonCareOverviewDto(
    Guid SeasonId,
    decimal TotalNetCost,
    decimal TotalVatAmount,
    decimal TotalGrossCost,
    decimal FertilizerTotalCost,
    decimal PestSprayTotalCost,
    decimal TillageTotalCost,
    decimal WeedSprayTotalCost,
    decimal PruningTotalCost,
    decimal OtherTotalCost,
    IReadOnlyList<FieldCareCostRollupDto> ByField,
    IReadOnlyList<FieldCareLogDto> Entries);

public record UpsertFieldCareLogPayload(
    Guid FieldId,
    CareCategory Category,
    DateOnly PerformedAt,
    TillageSubType TillageSubType = TillageSubType.None,
    string? ProductName = null,
    string? TargetPestOrPurpose = null,
    decimal? QuantityApplied = null,
    string? QuantityUnit = null,
    decimal? LaborDays = null,
    decimal NetCost = 0m,
    decimal VatRate = 0m,
    string? Notes = null);

public static class FieldCareMapper
{
    public static FieldCareLogDto ToDto(FieldCareLog log, string? fieldNameOverride = null) =>
        new(
            log.Id,
            log.SeasonId,
            log.FieldId,
            fieldNameOverride ?? log.Field?.Name ?? string.Empty,
            log.Category,
            log.TillageSubType,
            log.PerformedAt,
            log.ProductName,
            log.TargetPestOrPurpose,
            log.QuantityApplied,
            log.QuantityUnit,
            log.LaborDays,
            log.NetCost,
            log.VatRate,
            log.VatAmount,
            log.TotalCost,
            log.Notes);

    public static void ApplyPayload(FieldCareLog entity, UpsertFieldCareLogPayload data)
    {
        entity.FieldId = data.FieldId;
        entity.Category = data.Category;
        entity.TillageSubType = data.Category == CareCategory.MechanicalTillage
            ? data.TillageSubType
            : TillageSubType.None;
        entity.PerformedAt = data.PerformedAt;
        entity.ProductName = string.IsNullOrWhiteSpace(data.ProductName) ? null : data.ProductName.Trim();
        entity.TargetPestOrPurpose = string.IsNullOrWhiteSpace(data.TargetPestOrPurpose) ? null : data.TargetPestOrPurpose.Trim();
        entity.QuantityApplied = data.QuantityApplied;
        entity.QuantityUnit = string.IsNullOrWhiteSpace(data.QuantityUnit) ? null : data.QuantityUnit.Trim();
        entity.LaborDays = data.LaborDays;
        entity.NetCost = Math.Round(data.NetCost, 2, MidpointRounding.AwayFromZero);
        entity.VatRate = Math.Round(data.VatRate, 2, MidpointRounding.AwayFromZero);
        entity.VatAmount = entity.VatRate > 0m
            ? Math.Round(entity.NetCost * (entity.VatRate / 100m), 2, MidpointRounding.AwayFromZero)
            : 0m;
        entity.TotalCost = entity.NetCost + entity.VatAmount;
        entity.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();
    }
}
