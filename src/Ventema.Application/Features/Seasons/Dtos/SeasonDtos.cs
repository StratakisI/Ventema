using Ventema.Application.Features.Fields;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Seasons;

public record HarvestSeasonDto(
    Guid Id,
    Guid OwnerId,
    string OwnerName,
    bool IsOwner,
    string Name,
    int StartYear,
    int EndYear,
    SeasonStatus Status,
    string? Notes);

public record SeasonFieldPlanDto(
    Guid Id,
    Guid SeasonId,
    Guid FieldId,
    string FieldName,
    decimal? AreaStremmata,
    int? TotalTreeCount,
    int PriorityOrder,
    DateOnly? PlannedStartDate,
    FieldPlanStatus Status,
    decimal? EstimatedSacks,
    decimal LoggedSacksCount,
    decimal LoggedTotalOlivesKg,
    int DistinctHarvestDays,
    RoadAccessType RoadAccessType,
    WetWeatherAccess WetWeatherAccess,
    bool? CanExitDuringRain,
    FieldWeatherAdvisoryLevel WeatherAdvisoryLevel,
    string WeatherAdvisoryCode,
    bool SuggestWeatherSwap,
    string? Notes);
