using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ventema.Application;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Care;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Harvests;
using Ventema.Application.Features.Mill;
using Ventema.Application.Features.Sales;
using Ventema.Application.Features.Seasons;
using Ventema.Application.Features.Water;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;
using Ventema.Infrastructure.Persistence;
using Xunit;

namespace Ventema.Application.UnitTests;

public class FieldsFeatureTests
{
    private sealed class SwitchableUserContext : ICurrentUserService
    {
        public Guid? UserId { get; set; }
        public string? Email { get; set; }
        public bool IsAuthenticated => UserId.HasValue;
    }

    private sealed class FakeWeatherService(IReadOnlyList<DailyForecastDto> forecast) : IWeatherForecastService
    {
        public Task<IReadOnlyList<DailyForecastDto>> GetSevenDayForecastAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(forecast);
    }

    private static (ServiceProvider Provider, SwitchableUserContext UserCtx) BuildTestProvider(
        string dbName,
        IReadOnlyList<DailyForecastDto>? forecast = null)
    {
        var userCtx = new SwitchableUserContext();
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddSingleton<ICurrentUserService>(userCtx);
        services.AddSingleton<IWeatherForecastService>(
            new FakeWeatherService(forecast ?? []));

        return (services.BuildServiceProvider(), userCtx);
    }

    [Fact]
    public async Task CreateField_Extracts_PolygonCentroid_And_Sums_TreeGroups()
    {
        var ownerId = Guid.CreateVersion7();
        var (provider, userCtx) = BuildTestProvider($"fields_create_{Guid.NewGuid():N}");
        await using var _ = provider;

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = ownerId, Email = "owner@ventema.gr", DisplayName = "Πατέρας" });
            await db.SaveChangesAsync();
        }

        userCtx.UserId = ownerId;
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        const string polygonJson = """
        {
          "type": "Polygon",
          "coordinates": [[[25.100, 35.200], [25.102, 35.200], [25.102, 35.202], [25.100, 35.202], [25.100, 35.200]]]
        }
        """;

        var created = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Πέρα Μεριά",
            AreaStremmata: 4.5m,
            IsAreaFromPolygon: true,
            BoundaryGeoJson: polygonJson,
            TerrainType: TerrainType.GentleSlope,
            SoilType: SoilType.Calcareous,
            RoadAccessType: RoadAccessType.PassableRuralRoad,
            WetWeatherAccess: WetWeatherAccess.NeedsDryingAfterRain,
            CanExitDuringRain: false,
            HasIrrigation: true,
            IrrigationMethod: IrrigationMethod.Drip,
            HasLimiters: true,
            LimiterType: LimiterType.PressureCompensating,
            LimiterFlowLph: 4m,
            LimitersPerTree: 4,
            TreeGroups:
            [
                new FieldTreeGroupInput("Παλιές Ελιές", 60, TreeAgeBracket.Mature50To100, null, "Κορωνέικη"),
                new FieldTreeGroupInput("Νέα Φύτευση", 25, TreeAgeBracket.YoungUnder10, 2022, "Κορωνέικη")
            ])));

        Assert.Equal("Πέρα Μεριά", created.Name);
        Assert.Equal(85, created.TotalTreeCount);
        Assert.Equal(2, created.TreeGroups.Count);
        Assert.NotNull(created.PinLatitude);
        Assert.NotNull(created.PinLongitude);
        Assert.InRange(created.PinLatitude!.Value, 35.200, 35.202);
        Assert.InRange(created.PinLongitude!.Value, 25.100, 25.102);
        Assert.False(created.CanExitDuringRain);
    }

    [Fact]
    public async Task Stakeholder_Sharing_Enforces_Owner_Editor_Viewer_And_Invitation_Rules()
    {
        var fatherId = Guid.CreateVersion7();
        var sonId = Guid.CreateVersion7();
        var strangerId = Guid.CreateVersion7();

        var (provider, userCtx) = BuildTestProvider($"fields_sharing_{Guid.NewGuid():N}");
        await using var _ = provider;

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.AddRange(
                new UserProfile { Id = fatherId, Email = "father@ventema.gr", DisplayName = "Κώστας" },
                new UserProfile { Id = sonId, Email = "son@ventema.gr", DisplayName = "Νίκος" },
                new UserProfile { Id = strangerId, Email = "stranger@ventema.gr", DisplayName = "Ξένος" });
            await db.SaveChangesAsync();
        }

        userCtx.UserId = fatherId;
        Guid fieldId;
        string inviteToken;

        using (var scope = provider.CreateScope())
        {
            var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
            var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
                Name: "Καμίνια",
                AreaStremmata: 6.2m,
                TotalTreeCount: 120)));
            fieldId = field.Id;

            // Add offline/unregistered absentee co-owner via email (40% net oil, 0% expenses)
            var pendingOwner = await mediator.Send(new AddFieldStakeholderCommand(
                FieldId: fieldId,
                ExternalName: "Θείος Μανώλης",
                Email: "uncle@ventema.gr",
                AccessRole: FieldAccessRole.Viewer,
                RelationshipType: StakeholderRelationship.CoOwner,
                NetOilSharePercent: 40m,
                ExpenseSharePercent: 0m));

            Assert.False(pendingOwner.IsRegisteredUser);
            Assert.False(string.IsNullOrWhiteSpace(pendingOwner.InvitationToken));
            inviteToken = pendingOwner.InvitationToken!;

            //Exceeding 100% total oil share should fail validation
            await Assert.ThrowsAsync<ValidationException>(() =>
                mediator.Send(new AddFieldStakeholderCommand(
                    FieldId: fieldId,
                    ExternalName: "Υπερβολικό Μερίδιο",
                    Email: null,
                    AccessRole: FieldAccessRole.Viewer,
                    RelationshipType: StakeholderRelationship.CoOwner,
                    NetOilSharePercent: 65m,
                    ExpenseSharePercent: 0m)));

            // Add son (already registered) as Editor with 30% share
            var sonShare = await mediator.Send(new AddFieldStakeholderCommand(
                FieldId: fieldId,
                ExternalName: null,
                Email: "son@ventema.gr",
                AccessRole: FieldAccessRole.Editor,
                RelationshipType: StakeholderRelationship.FamilyHelper,
                NetOilSharePercent: 30m,
                ExpenseSharePercent: 50m));

            Assert.True(sonShare.IsRegisteredUser);
            Assert.Equal(sonId, sonShare.UserId);
        }

        // Stranger cannot read field
        userCtx.UserId = strangerId;
        using (var strangerScope = provider.CreateScope())
        {
            var mediator = strangerScope.ServiceProvider.GetRequiredService<IMediator>();
            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                mediator.Send(new GetFieldByIdQuery(fieldId)));

            // Now stranger claims the Uncle's invitation token -> becomes Viewer!
            var accepted = await mediator.Send(new AcceptFieldInvitationCommand(inviteToken));
            Assert.Equal(FieldAccessRole.Viewer, accepted.MyRole);

            // Viewer still cannot update or delete field
            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                mediator.Send(new UpdateFieldCommand(fieldId, new UpsertFieldPayload(Name: "Hacked"))));
        }

        // Son (Editor) CAN update field details, but CANNOT delete the field
        userCtx.UserId = sonId;
        using (var sonScope = provider.CreateScope())
        {
            var mediator = sonScope.ServiceProvider.GetRequiredService<IMediator>();
            var updated = await mediator.Send(new UpdateFieldCommand(
                fieldId,
                new UpsertFieldPayload(Name: "Καμίνια (Ανανεωμένο)", AreaStremmata: 6.2m, TotalTreeCount: 125)));

            Assert.Equal(125, updated.TotalTreeCount);

            await Assert.ThrowsAsync<ForbiddenAccessException>(() =>
                mediator.Send(new DeleteFieldCommand(fieldId)));
        }
    }

    [Fact]
    public async Task GetFieldWeatherQuery_Flags_HighRainOrMudTrapRisk_When_ExitInRainIsFalse()
    {
        var ownerId = Guid.CreateVersion7();
        var rainyForecast = new List<DailyForecastDto>
        {
            new(DateOnly.FromDateTime(DateTime.UtcNow), 10m, 16m, 85, 12.4m, 28m),
            new(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), 9m, 15m, 20, 0m, 12m)
        };

        var (provider, userCtx) = BuildTestProvider($"fields_wx_{Guid.NewGuid():N}", rainyForecast);
        await using var _ = provider;

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = ownerId, Email = "wx@ventema.gr", DisplayName = "Μαρία" });
            await db.SaveChangesAsync();
        }

        userCtx.UserId = ownerId;
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Λάκκος",
            PinLatitude: 35.31,
            PinLongitude: 25.14,
            RoadAccessType: RoadAccessType.Rough4x4Only,
            WetWeatherAccess: WetWeatherAccess.InaccessibleWhenWet,
            CanExitDuringRain: false)));

        var wx = await mediator.Send(new GetFieldWeatherQuery(field.Id));

        Assert.Equal(FieldWeatherAdvisoryLevel.HighRainOrMudTrapRisk, wx.AdvisoryLevel);
        Assert.Equal("RAIN_EXIT_OR_MUD_RISK", wx.AdvisoryCode);
        Assert.Equal(2, wx.Days.Count);
    }

    [Fact]
    public async Task CreateField_Rejects_Decimal_Or_Missing_Rent_And_Accepts_Whole_Integers()
    {
        var ownerId = Guid.CreateVersion7();
        var (provider, userCtx) = BuildTestProvider($"fields_rent_val_{Guid.NewGuid():N}");
        await using var _ = provider;

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = ownerId, Email = "rent@ventema.gr", DisplayName = "Γιάννης" });
            await db.SaveChangesAsync();
        }

        userCtx.UserId = ownerId;
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // Float cash rent rejected
        await Assert.ThrowsAsync<ValidationException>(() =>
            mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
                Name: "Ενοίκιο 1",
                OwnershipType: FieldOwnershipType.RentedCash,
                AnnualRentCash: 250.50m))));

        // Float oil-per-tree rent now succeeds (up to 3 decimal places)
        var validOilRent = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Ενοίκιο σε Λάδι",
            OwnershipType: FieldOwnershipType.RentedOilPerTree,
            RentOilKgPerTree: 1.5m)));

        Assert.Equal(1.5m, validOilRent.RentOilKgPerTree);

        // Too many decimal places on oil-per-tree rent rejected
        await Assert.ThrowsAsync<ValidationException>(() =>
            mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
                Name: "Ενοίκιο 2",
                OwnershipType: FieldOwnershipType.RentedOilPerTree,
                RentOilKgPerTree: 1.5555m))));

        // Missing rent rejected
        await Assert.ThrowsAsync<ValidationException>(() =>
            mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
                Name: "Ενοίκιο 3",
                OwnershipType: FieldOwnershipType.RentedCash,
                AnnualRentCash: null))));

        // Whole integer rent succeeds
        var validCash = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Ενοίκιο Καθαρό",
            OwnershipType: FieldOwnershipType.RentedCash,
            AnnualRentCash: 400m)));

        Assert.Equal(400m, validCash.AnnualRentCash);
    }

    [Fact]
    public async Task DeleteField_Removes_All_Related_Data_Cleanly()
    {
        var ownerId = Guid.CreateVersion7();
        var (provider, userCtx) = BuildTestProvider($"fields_delete_all_{Guid.NewGuid():N}");
        await using var _ = provider;

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = ownerId, Email = "del@ventema.gr", DisplayName = "Νίκος" });
            await db.SaveChangesAsync();
        }

        userCtx.UserId = ownerId;
        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Προς Διαγραφή",
            TotalTreeCount: 50,
            TreeGroups: [new FieldTreeGroupInput("Ομάδα Α", 50)])));

        await mediator.Send(new AddFieldStakeholderCommand(
            field.Id, "Συνεργάτης", null, FieldAccessRole.Viewer, StakeholderRelationship.CoOwner, 20m, 0m));

        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));
        await mediator.Send(new UpsertSeasonFieldPlanCommand(season.Id, field.Id));
        await mediator.Send(new CreateHarvestLogCommand(season.Id, new UpsertHarvestLogPayload(
            field.Id, new DateOnly(2026, 12, 1), HarvestContainerType.Sack, 10m, 45m)));
        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            new DateOnly(2026, 12, 2), "Mill", 450m, 90m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(field.Id)])));
        await mediator.Send(new CreateFieldCareLogCommand(season.Id, new UpsertFieldCareLogPayload(
            field.Id, CareCategory.Fertilizer, new DateOnly(2026, 3, 1), NetCost: 50m)));
        await mediator.Send(new CreateWaterLogCommand(season.Id, new UpsertWaterLogPayload(
            field.Id, WaterSourceType.Rainfall, new DateOnly(2026, 10, 1), RainfallMm: 20m)));
        await mediator.Send(new CreateOilSaleCommand(season.Id, new UpsertOilSalePayload(
            new DateOnly(2026, 12, 5), 50m, 8m, FieldId: field.Id)));

        await mediator.Send(new DeleteFieldCommand(field.Id));

        var verifyDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Empty(verifyDb.Fields.Where(f => f.Id == field.Id));
        Assert.Empty(verifyDb.FieldTreeGroups.Where(g => g.FieldId == field.Id));
        Assert.Empty(verifyDb.FieldStakeholders.Where(s => s.FieldId == field.Id));
        Assert.Empty(verifyDb.SeasonFieldPlans.Where(p => p.FieldId == field.Id));
        Assert.Empty(verifyDb.HarvestLogs.Where(h => h.FieldId == field.Id));
        Assert.Empty(verifyDb.MillBatchFields.Where(a => a.FieldId == field.Id));
        Assert.Empty(verifyDb.MillBatches.Where(b => b.SeasonId == season.Id));
        Assert.Empty(verifyDb.FieldCareLogs.Where(c => c.FieldId == field.Id));
        Assert.Empty(verifyDb.WaterLogs.Where(w => w.FieldId == field.Id));
        Assert.Empty(verifyDb.OilSales.Where(s => s.FieldId == field.Id));
    }
}
