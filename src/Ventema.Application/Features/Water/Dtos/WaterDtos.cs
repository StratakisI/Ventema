using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Water;

public record WaterLogDto(
    Guid Id,
    Guid SeasonId,
    Guid FieldId,
    string FieldName,
    WaterSourceType SourceType,
    DateOnly Date,
    decimal? DurationHours,
    decimal? WaterVolumeCubicMeters,
    decimal? RainfallMm,
    decimal? Cost,
    string? Notes);

public record SeasonWaterOverviewDto(
    Guid SeasonId,
    int IrrigationEventsCount,
    decimal TotalIrrigationHours,
    decimal TotalIrrigatedCubicMeters,
    decimal TotalIrrigationCost,
    int RainEventsCount,
    decimal TotalRainfallMm,
    IReadOnlyList<WaterLogDto> Entries);

public record UpsertWaterLogPayload(
    Guid FieldId,
    WaterSourceType SourceType,
    DateOnly Date,
    decimal? DurationHours = null,
    decimal? WaterVolumeCubicMeters = null,
    decimal? RainfallMm = null,
    decimal? Cost = null,
    string? Notes = null);

public static class WaterLogMapper
{
    public static WaterLogDto ToDto(WaterLog log, string? fieldNameOverride = null) =>
        new(
            log.Id,
            log.SeasonId,
            log.FieldId,
            fieldNameOverride ?? log.Field?.Name ?? string.Empty,
            log.SourceType,
            log.Date,
            log.DurationHours,
            log.WaterVolumeCubicMeters,
            log.RainfallMm,
            log.Cost,
            log.Notes);

    public static void ApplyPayload(WaterLog entity, UpsertWaterLogPayload data, Field field)
    {
        entity.FieldId = field.Id;
        entity.SourceType = data.SourceType;
        entity.Date = data.Date;
        entity.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();

        if (data.SourceType == WaterSourceType.Irrigation)
        {
            entity.DurationHours = data.DurationHours;
            entity.RainfallMm = null;
            entity.Cost = data.Cost;

            var volumeM3 = data.WaterVolumeCubicMeters;
            if (!volumeM3.HasValue &&
                data.DurationHours is > 0m &&
                field.TotalTreeCount is > 0 &&
                field.HasIrrigation &&
                field.HasLimiters &&
                field.LimiterFlowLph is > 0m)
            {
                var limitersPerTree = field.LimitersPerTree is > 0 ? field.LimitersPerTree.Value : 1;
                var totalLiters = field.TotalTreeCount.Value * limitersPerTree * field.LimiterFlowLph.Value * data.DurationHours.Value;
                volumeM3 = Math.Round(totalLiters / 1000m, 2, MidpointRounding.AwayFromZero);
            }

            entity.WaterVolumeCubicMeters = volumeM3;
        }
        else
        {
            entity.DurationHours = null;
            entity.WaterVolumeCubicMeters = null;
            entity.Cost = null;
            entity.RainfallMm = data.RainfallMm;
        }
    }
}
