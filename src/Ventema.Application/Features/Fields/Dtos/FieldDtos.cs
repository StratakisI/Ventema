using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Fields;

public record FieldTreeGroupDto(
    Guid Id,
    string Label,
    int TreeCount,
    TreeAgeBracket AgeBracket,
    int? PlantingYear,
    string? Variety,
    OlivePurpose Purpose);

public record FieldTreeGroupInput(
    string Label,
    int TreeCount,
    TreeAgeBracket AgeBracket = TreeAgeBracket.Unknown,
    int? PlantingYear = null,
    string? Variety = null,
    OlivePurpose Purpose = OlivePurpose.Oil);

public record FieldStakeholderDto(
    Guid Id,
    Guid? UserId,
    string DisplayName,
    string? Email,
    bool IsRegisteredUser,
    string? InvitationToken,
    FieldAccessRole AccessRole,
    StakeholderRelationship RelationshipType,
    decimal NetOilSharePercent,
    decimal ExpenseSharePercent);

public record FieldSummaryDto(
    Guid Id,
    string Name,
    Guid OwnerId,
    string OwnerName,
    FieldAccessRole MyRole,
    FieldOwnershipType OwnershipType,
    decimal? AnnualRentCash,
    decimal? RentOilKgPerTree,
    string? LandlordName,
    decimal? AreaStremmata,
    bool IsAreaFromPolygon,
    bool HasLocation,
    double? PinLatitude,
    double? PinLongitude,
    int? TotalTreeCount,
    string? PrimaryVariety,
    TerrainType TerrainType,
    RoadAccessType RoadAccessType,
    WetWeatherAccess WetWeatherAccess,
    bool? CanExitDuringRain,
    bool HasIrrigation,
    int StakeholderCount);

public record FieldDetailDto(
    Guid Id,
    string Name,
    Guid OwnerId,
    string OwnerName,
    FieldAccessRole MyRole,
    FieldOwnershipType OwnershipType,
    decimal? AnnualRentCash,
    decimal? RentOilKgPerTree,
    string? LandlordName,
    decimal? AreaStremmata,
    bool IsAreaFromPolygon,
    double? PinLatitude,
    double? PinLongitude,
    string? BoundaryGeoJson,
    int? TotalTreeCount,
    TreeAgeBracket PrimaryAgeBracket,
    int? ApproximateAgeYears,
    string? PrimaryVariety,
    TerrainType TerrainType,
    SoilType SoilType,
    string? SoilNotes,
    RoadAccessType RoadAccessType,
    WetWeatherAccess WetWeatherAccess,
    bool? CanExitDuringRain,
    string? AccessNotes,
    bool HasIrrigation,
    IrrigationMethod IrrigationMethod,
    bool HasLimiters,
    LimiterType LimiterType,
    decimal? LimiterFlowLph,
    int? LimitersPerTree,
    string? Notes,
    IReadOnlyList<FieldTreeGroupDto> TreeGroups,
    IReadOnlyList<FieldStakeholderDto> Stakeholders);

public record UpsertFieldPayload(
    string Name,
    decimal? AreaStremmata = null,
    bool IsAreaFromPolygon = false,
    double? PinLatitude = null,
    double? PinLongitude = null,
    string? BoundaryGeoJson = null,
    int? TotalTreeCount = null,
    TreeAgeBracket PrimaryAgeBracket = TreeAgeBracket.Unknown,
    int? ApproximateAgeYears = null,
    string? PrimaryVariety = null,
    TerrainType TerrainType = TerrainType.Unknown,
    SoilType SoilType = SoilType.Unknown,
    string? SoilNotes = null,
    RoadAccessType RoadAccessType = RoadAccessType.Unknown,
    WetWeatherAccess WetWeatherAccess = WetWeatherAccess.Unknown,
    bool? CanExitDuringRain = null,
    string? AccessNotes = null,
    bool HasIrrigation = false,
    IrrigationMethod IrrigationMethod = IrrigationMethod.None,
    bool HasLimiters = false,
    LimiterType LimiterType = LimiterType.None,
    decimal? LimiterFlowLph = null,
    int? LimitersPerTree = null,
    string? Notes = null,
    IReadOnlyList<FieldTreeGroupInput>? TreeGroups = null,
    FieldOwnershipType OwnershipType = FieldOwnershipType.Owned,
    decimal? AnnualRentCash = null,
    decimal? RentOilKgPerTree = null,
    string? LandlordName = null);

public enum FieldWeatherAdvisoryLevel
{
    NoLocation = 0,
    Favorable = 1,
    CautionWetAccess = 2,
    HighRainOrMudTrapRisk = 3
}

public record FieldWeatherForecastDto(
    Guid FieldId,
    double? Latitude,
    double? Longitude,
    FieldWeatherAdvisoryLevel AdvisoryLevel,
    string AdvisoryCode,
    IReadOnlyList<DailyForecastDto> Days);

public static class FieldMapper
{
    public static FieldSummaryDto ToSummaryDto(Field field, FieldAccessRole myRole) =>
        new(
            field.Id,
            field.Name,
            field.OwnerId,
            field.Owner?.DisplayName ?? string.Empty,
            myRole,
            field.OwnershipType,
            field.AnnualRentCash,
            field.RentOilKgPerTree,
            field.LandlordName,
            field.AreaStremmata,
            field.IsAreaFromPolygon,
            field.PinLatitude.HasValue && field.PinLongitude.HasValue,
            field.PinLatitude,
            field.PinLongitude,
            field.TotalTreeCount,
            field.PrimaryVariety,
            field.TerrainType,
            field.RoadAccessType,
            field.WetWeatherAccess,
            field.CanExitDuringRain,
            field.HasIrrigation,
            field.Stakeholders.Count);

    public static FieldDetailDto ToDetailDto(Field field, FieldAccessRole myRole) =>
        new(
            field.Id,
            field.Name,
            field.OwnerId,
            field.Owner?.DisplayName ?? string.Empty,
            myRole,
            field.OwnershipType,
            field.AnnualRentCash,
            field.RentOilKgPerTree,
            field.LandlordName,
            field.AreaStremmata,
            field.IsAreaFromPolygon,
            field.PinLatitude,
            field.PinLongitude,
            field.BoundaryGeoJson,
            field.TotalTreeCount,
            field.PrimaryAgeBracket,
            field.ApproximateAgeYears,
            field.PrimaryVariety,
            field.TerrainType,
            field.SoilType,
            field.SoilNotes,
            field.RoadAccessType,
            field.WetWeatherAccess,
            field.CanExitDuringRain,
            field.AccessNotes,
            field.HasIrrigation,
            field.IrrigationMethod,
            field.HasLimiters,
            field.LimiterType,
            field.LimiterFlowLph,
            field.LimitersPerTree,
            field.Notes,
            field.TreeGroups
                .OrderBy(g => g.CreatedAtUtc)
                .Select(g => new FieldTreeGroupDto(
                    g.Id,
                    g.Label,
                    g.TreeCount,
                    g.AgeBracket,
                    g.PlantingYear,
                    g.Variety,
                    g.Purpose))
                .ToList(),
            field.Stakeholders
                .OrderByDescending(s => s.AccessRole)
                .ThenBy(s => s.CreatedAtUtc)
                .Select(ToStakeholderDto)
                .ToList());

    public static FieldStakeholderDto ToStakeholderDto(FieldStakeholder s) =>
        new(
            s.Id,
            s.UserId,
            s.User?.DisplayName ?? s.ExternalName ?? s.ExternalEmail ?? "Collaborator",
            s.User?.Email ?? s.ExternalEmail,
            s.UserId.HasValue,
            s.UserId.HasValue ? null : s.InvitationToken,
            s.AccessRole,
            s.RelationshipType,
            s.NetOilSharePercent,
            s.ExpenseSharePercent);
}
