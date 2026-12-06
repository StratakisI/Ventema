using MediatR;
using Microsoft.EntityFrameworkCore;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Geo;
using Ventema.Application.Common.Interfaces;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Fields;

public record CreateFieldCommand(UpsertFieldPayload Data) : IRequest<FieldDetailDto>;

public class CreateFieldCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateFieldCommand, FieldDetailDto>
{
    public async Task<FieldDetailDto> Handle(CreateFieldCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var owner = await dbContext.UserProfiles
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("Producer profile was not found.");

        var field = new Field
        {
            OwnerId = owner.Id,
            Owner = owner
        };

        ApplyFieldPayload(field, request.Data);

        dbContext.Fields.Add(field);
        await dbContext.SaveChangesAsync(cancellationToken);

        return FieldMapper.ToDetailDto(field, FieldAccessRole.Owner);
    }

    internal static void ApplyFieldPayload(Field field, UpsertFieldPayload data)
    {
        var pinLat = data.PinLatitude;
        var pinLng = data.PinLongitude;
        var cleanGeoJson = string.IsNullOrWhiteSpace(data.BoundaryGeoJson) ? null : data.BoundaryGeoJson.Trim();

        if (!pinLat.HasValue && !pinLng.HasValue && cleanGeoJson is not null &&
            GeoJsonHelper.TryValidateAndGetCentroid(cleanGeoJson, out var centroid) &&
            centroid.HasValue)
        {
            pinLat = centroid.Value.Latitude;
            pinLng = centroid.Value.Longitude;
        }

        var groups = data.TreeGroups ?? [];
        var computedTreeCount = data.TotalTreeCount;
        if (!computedTreeCount.HasValue && groups.Count > 0)
        {
            computedTreeCount = groups.Sum(g => g.TreeCount);
        }

        field.Name = data.Name.Trim();
        field.OwnershipType = data.OwnershipType;
        field.AnnualRentCash = data.OwnershipType == FieldOwnershipType.RentedCash ? data.AnnualRentCash : null;
        field.RentOilKgPerTree = data.OwnershipType == FieldOwnershipType.RentedOilPerTree ? data.RentOilKgPerTree : null;
        field.LandlordName = data.OwnershipType == FieldOwnershipType.Owned || string.IsNullOrWhiteSpace(data.LandlordName)
            ? null
            : data.LandlordName.Trim();
        field.AreaStremmata = data.AreaStremmata;
        field.IsAreaFromPolygon = data.IsAreaFromPolygon && cleanGeoJson is not null;
        field.PinLatitude = pinLat;
        field.PinLongitude = pinLng;
        field.BoundaryGeoJson = cleanGeoJson;
        field.TotalTreeCount = computedTreeCount;
        field.PrimaryAgeBracket = data.PrimaryAgeBracket;
        field.ApproximateAgeYears = data.ApproximateAgeYears;
        field.PrimaryVariety = string.IsNullOrWhiteSpace(data.PrimaryVariety) ? null : data.PrimaryVariety.Trim();
        field.TerrainType = data.TerrainType;
        field.SoilType = data.SoilType;
        field.SoilNotes = string.IsNullOrWhiteSpace(data.SoilNotes) ? null : data.SoilNotes.Trim();
        field.RoadAccessType = data.RoadAccessType;
        field.WetWeatherAccess = data.WetWeatherAccess;
        field.CanExitDuringRain = data.CanExitDuringRain;
        field.AccessNotes = string.IsNullOrWhiteSpace(data.AccessNotes) ? null : data.AccessNotes.Trim();
        field.HasIrrigation = data.HasIrrigation;
        field.IrrigationMethod = data.HasIrrigation ? data.IrrigationMethod : IrrigationMethod.None;
        field.HasLimiters = data.HasIrrigation && data.HasLimiters;
        field.LimiterType = data.HasIrrigation && data.HasLimiters ? data.LimiterType : LimiterType.None;
        field.LimiterFlowLph = data.HasIrrigation && data.HasLimiters ? data.LimiterFlowLph : null;
        field.LimitersPerTree = data.HasIrrigation && data.HasLimiters ? data.LimitersPerTree : null;
        field.Notes = string.IsNullOrWhiteSpace(data.Notes) ? null : data.Notes.Trim();

        field.TreeGroups.Clear();
        foreach (var g in groups)
        {
            field.TreeGroups.Add(new FieldTreeGroup
            {
                FieldId = field.Id,
                Label = g.Label.Trim(),
                TreeCount = g.TreeCount,
                AgeBracket = g.AgeBracket,
                PlantingYear = g.PlantingYear,
                Variety = string.IsNullOrWhiteSpace(g.Variety) ? null : g.Variety.Trim(),
                Purpose = g.Purpose
            });
        }
    }
}

public record UpdateFieldCommand(Guid FieldId, UpsertFieldPayload Data) : IRequest<FieldDetailDto>;

public class UpdateFieldCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateFieldCommand, FieldDetailDto>
{
    public async Task<FieldDetailDto> Handle(UpdateFieldCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, role) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Editor,
            includeDetails: true,
            asTracking: true,
            cancellationToken);

        foreach (var existingGroup in field.TreeGroups.ToList())
        {
            dbContext.FieldTreeGroups.Remove(existingGroup);
        }

        CreateFieldCommandHandler.ApplyFieldPayload(field, request.Data);
        await dbContext.SaveChangesAsync(cancellationToken);

        return FieldMapper.ToDetailDto(field, role);
    }
}

public record DeleteFieldCommand(Guid FieldId) : IRequest;

public class DeleteFieldCommandHandler(
    IApplicationDbContext dbContext,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteFieldCommand>
{
    public async Task Handle(DeleteFieldCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId
            ?? throw new UnauthorizedAppException("User is not authenticated.");

        var (field, _) = await FieldAccessEvaluator.LoadFieldWithRequiredRoleAsync(
            dbContext,
            request.FieldId,
            userId,
            FieldAccessRole.Owner,
            includeDetails: false,
            asTracking: true,
            cancellationToken);

        // Remove direct oil sales for this field
        var directSales = await dbContext.OilSales
            .Where(s => s.FieldId == field.Id)
            .ToListAsync(cancellationToken);
        if (directSales.Count > 0)
        {
            dbContext.OilSales.RemoveRange(directSales);
        }

        // Remove mill batch allocations for this field (and any single-field mill batches that only belonged to it)
        var millAllocations = await dbContext.MillBatchFields
            .Where(a => a.FieldId == field.Id)
            .ToListAsync(cancellationToken);
        if (millAllocations.Count > 0)
        {
            var affectedBatchIds = millAllocations.Select(a => a.MillBatchId).Distinct().ToList();
            dbContext.MillBatchFields.RemoveRange(millAllocations);

            var singleFieldBatches = await dbContext.MillBatches
                .Where(b => affectedBatchIds.Contains(b.Id) && b.AllocationMode == MillAllocationMode.SingleField)
                .ToListAsync(cancellationToken);
            if (singleFieldBatches.Count > 0)
            {
                dbContext.MillBatches.RemoveRange(singleFieldBatches);
            }
        }

        // Clean up dependent collections explicitly so both PostgreSQL and InMemory providers remove everything
        var harvestLogs = await dbContext.HarvestLogs.Where(h => h.FieldId == field.Id).ToListAsync(cancellationToken);
        if (harvestLogs.Count > 0) dbContext.HarvestLogs.RemoveRange(harvestLogs);

        var careLogs = await dbContext.FieldCareLogs.Where(c => c.FieldId == field.Id).ToListAsync(cancellationToken);
        if (careLogs.Count > 0) dbContext.FieldCareLogs.RemoveRange(careLogs);

        var waterLogs = await dbContext.WaterLogs.Where(w => w.FieldId == field.Id).ToListAsync(cancellationToken);
        if (waterLogs.Count > 0) dbContext.WaterLogs.RemoveRange(waterLogs);

        var plans = await dbContext.SeasonFieldPlans.Where(p => p.FieldId == field.Id).ToListAsync(cancellationToken);
        if (plans.Count > 0) dbContext.SeasonFieldPlans.RemoveRange(plans);

        dbContext.Fields.Remove(field);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
