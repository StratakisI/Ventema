using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Harvests;

public record HarvestLogDto(
    Guid Id,
    Guid SeasonId,
    Guid FieldId,
    string FieldName,
    Guid LoggedByUserId,
    string LoggedByName,
    DateOnly HarvestDate,
    string? CrewName,
    HarvestContainerType ContainerType,
    decimal ContainerCount,
    decimal? UnitWeightKg,
    decimal? EstimatedTotalKg,
    int DaysCount,
    int? WorkersCount,
    bool HasPaidWorkers,
    decimal? PaidWorkerDays,
    decimal? LaborTotalCost,
    decimal? UnpaidFamilyWorkerDays,
    string? Notes);

public record FieldHarvestRollupDto(
    Guid FieldId,
    string FieldName,
    int EntriesCount,
    int DistinctDays,
    decimal TotalSacks,
    decimal TotalCrates,
    decimal TotalTrailers,
    decimal TotalEstimatedKg,
    decimal TotalPaidWorkerDays,
    decimal TotalLaborCost,
    decimal TotalUnpaidFamilyDays);

public record SeasonHarvestOverviewDto(
    Guid SeasonId,
    decimal TotalEstimatedKg,
    decimal TotalSacks,
    decimal TotalCrates,
    decimal TotalTrailers,
    decimal TotalPaidWorkerDays,
    decimal TotalLaborCost,
    int DistinctHarvestDays,
    IReadOnlyList<FieldHarvestRollupDto> ByField,
    IReadOnlyList<HarvestLogDto> Entries);

public record UpsertHarvestLogPayload(
    Guid FieldId,
    DateOnly HarvestDate,
    HarvestContainerType ContainerType = HarvestContainerType.Sack,
    decimal ContainerCount = 1m,
    decimal? UnitWeightKg = null,
    decimal? EstimatedTotalKg = null,
    string? CrewName = null,
    int DaysCount = 1,
    int? WorkersCount = null,
    bool HasPaidWorkers = false,
    decimal? PaidWorkerDays = null,
    decimal? LaborTotalCost = null,
    decimal? UnpaidFamilyWorkerDays = null,
    string? Notes = null);

public static class HarvestLogMapper
{
    public static HarvestLogDto ToDto(
        HarvestLog log,
        string? fieldNameOverride = null,
        string? userNameOverride = null) =>
        new(
            log.Id,
            log.SeasonId,
            log.FieldId,
            fieldNameOverride ?? log.Field?.Name ?? string.Empty,
            log.LoggedByUserId,
            userNameOverride ?? log.LoggedByUser?.DisplayName ?? string.Empty,
            log.HarvestDate,
            log.CrewName,
            log.ContainerType,
            log.ContainerCount,
            log.UnitWeightKg,
            log.EstimatedTotalKg,
            log.DaysCount,
            log.WorkersCount,
            log.HasPaidWorkers,
            log.PaidWorkerDays,
            log.LaborTotalCost,
            log.UnpaidFamilyWorkerDays,
            log.Notes);
}
