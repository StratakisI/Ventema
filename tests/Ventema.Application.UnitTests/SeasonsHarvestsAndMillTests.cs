using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ventema.Application;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Harvests;
using Ventema.Application.Features.Mill;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;
using Ventema.Infrastructure.Persistence;
using Xunit;

namespace Ventema.Application.UnitTests;

public class SeasonsHarvestsAndMillTests
{
    private sealed class TestUserContext(Guid userId) : ICurrentUserService
    {
        public Guid? UserId { get; set; } = userId;
        public string? Email => "grower@ventema.gr";
        public bool IsAuthenticated => true;
    }

    private sealed class RainTomorrowWeatherService : IWeatherForecastService
    {
        public Task<IReadOnlyList<DailyForecastDto>> GetSevenDayForecastAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default)
        {
            var days = new List<DailyForecastDto>
            {
                new(DateOnly.FromDateTime(DateTime.UtcNow), 9m, 15m, 80, 14m, 25m),
                new(DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)), 10m, 17m, 10, 0m, 10m)
            };
            return Task.FromResult<IReadOnlyList<DailyForecastDto>>(days);
        }
    }

    [Fact]
    public async Task Planner_Flags_WeatherSwap_And_HarvestLogs_Proportionally_Feed_MillBatch()
    {
        var userId = Guid.CreateVersion7();
        var dbName = $"phase3_e2e_{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddSingleton<ICurrentUserService>(new TestUserContext(userId));
        services.AddSingleton<IWeatherForecastService>(new RainTomorrowWeatherService());

        await using var provider = services.BuildServiceProvider();

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile
            {
                Id = userId,
                Email = "grower@ventema.gr",
                DisplayName = "Στράτος",
                DefaultSackWeightKg = 45m,
                DefaultCrateWeightKg = 22m
            });
            await db.SaveChangesAsync();
        }

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // 1. Create two fields: Field A (mud/exit risk) and Field B (paved all-weather road)
        var fieldA = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Πέρα Μεριά",
            AreaStremmata: 5m,
            PinLatitude: 35.25,
            PinLongitude: 25.12,
            RoadAccessType: RoadAccessType.Rough4x4Only,
            WetWeatherAccess: WetWeatherAccess.InaccessibleWhenWet,
            CanExitDuringRain: false)));

        var fieldB = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Δίπλα στο Δρόμο",
            AreaStremmata: 3.5m,
            PinLatitude: 35.26,
            PinLongitude: 25.13,
            RoadAccessType: RoadAccessType.PavedRoad,
            WetWeatherAccess: WetWeatherAccess.AllWeather,
            CanExitDuringRain: true)));

        // 2. Create Season 2026-2027 and schedule Field A (#1) then Field B (#2)
        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));
        Assert.Equal("2026-2027", season.Name);

        var planA = await mediator.Send(new UpsertSeasonFieldPlanCommand(
            season.Id, fieldA.Id, FieldPlanStatus.Planned, EstimatedSacks: 30m));
        var planB = await mediator.Send(new UpsertSeasonFieldPlanCommand(
            season.Id, fieldB.Id, FieldPlanStatus.Planned, EstimatedSacks: 20m));

        var planner = await mediator.Send(new GetSeasonPlannerQuery(season.Id, IncludeWeather: true));
        Assert.Equal(2, planner.Count);
        Assert.Equal(FieldWeatherAdvisoryLevel.HighRainOrMudTrapRisk, planner[0].WeatherAdvisoryLevel);
        Assert.True(planner[0].SuggestWeatherSwap); // Because Field B is AllWeather!

        // Reorder Field B ahead of Field A due to rain
        var reordered = await mediator.Send(new ReorderSeasonFieldPlansCommand(
            season.Id, [planB.Id, planA.Id]));
        Assert.Equal(fieldB.Id, reordered[0].FieldId);

        // 3. Granular Harvest Logs:
        //    - Field A takes 2 days (12 sacks on Dec 6 + 8 sacks on Dec 7 = 20 sacks * 45 kg = 900 kg)
        //    - Field B is picked on Dec 6 by Crew B (13.333... -> let's log 600 kg explicit or 12 sacks * 50 kg = 600 kg)
        await mediator.Send(new CreateHarvestLogCommand(season.Id, new UpsertHarvestLogPayload(
            FieldId: fieldA.Id,
            HarvestDate: new DateOnly(2026, 12, 6),
            ContainerType: HarvestContainerType.Sack,
            ContainerCount: 12m,
            CrewName: "Συνεργείο 1",
            HasPaidWorkers: true,
            PaidWorkerDays: 3m,
            LaborTotalCost: 180m)));

        await mediator.Send(new CreateHarvestLogCommand(season.Id, new UpsertHarvestLogPayload(
            FieldId: fieldA.Id,
            HarvestDate: new DateOnly(2026, 12, 7),
            ContainerType: HarvestContainerType.Sack,
            ContainerCount: 8m,
            CrewName: "Συνεργείο 1",
            HasPaidWorkers: true,
            PaidWorkerDays: 2m,
            LaborTotalCost: 120m)));

        await mediator.Send(new CreateHarvestLogCommand(season.Id, new UpsertHarvestLogPayload(
            FieldId: fieldB.Id,
            HarvestDate: new DateOnly(2026, 12, 6),
            ContainerType: HarvestContainerType.Sack,
            ContainerCount: 12m,
            UnitWeightKg: 50m,
            CrewName: "Οικογένεια",
            HasPaidWorkers: false,
            UnpaidFamilyWorkerDays: 3m)));

        var harvestOverview = await mediator.Send(new GetHarvestLogsQuery(season.Id));
        Assert.Equal(1500m, harvestOverview.TotalEstimatedKg); // 900 kg + 600 kg
        Assert.Equal(32m, harvestOverview.TotalSacks);
        Assert.Equal(300m, harvestOverview.TotalLaborCost);
        Assert.Equal(2, harvestOverview.DistinctHarvestDays);

        // Verify Field A plan automatically transitioned from Planned -> InProgress
        var updatedPlanner = await mediator.Send(new GetSeasonPlannerQuery(season.Id, IncludeWeather: false));
        var updatedPlanA = updatedPlanner.First(p => p.FieldId == fieldA.Id);
        Assert.Equal(FieldPlanStatus.InProgress, updatedPlanA.Status);
        Assert.Equal(20m, updatedPlanA.LoggedSacksCount);

        // 4. Olive Mill Batch combining Field A (900 kg = 60%) and Field B (600 kg = 40%):
        //    1,520 kg actual mill scale weight -> 300 kg gross oil, 10% mill oil retention -> 270 kg net oil
        var millBatch = await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 12, 8),
            MillName: "Ελαιοτριβείο Κρήτης",
            OlivesWeightKg: 1520m,
            OilProducedKg: 300m,
            PaymentMethod: MillPaymentMethod.OilRetention,
            MillRetainedPercent: 10m,
            QualityGrade: OilQualityGrade.ExtraVirgin,
            AcidityPercent: 0.32m,
            ExtractionTempClass: ExtractionTemperatureClass.ColdExtraction,
            ExtractionTempCelsius: 26.5m,
            AllocationMode: MillAllocationMode.ProportionalMultiField,
            FieldAllocations:
            [
                new MillFieldAllocationInput(fieldA.Id),
                new MillFieldAllocationInput(fieldB.Id)
            ])));

        Assert.Equal(19.74m, millBatch.YieldPercent);
        Assert.Equal(30m, millBatch.MillRetainedOilKg);
        Assert.Equal(270m, millBatch.NetOilReceivedKg);
        Assert.Equal(2, millBatch.Allocations.Count);

        var allocA = millBatch.Allocations.First(a => a.FieldId == fieldA.Id);
        var allocB = millBatch.Allocations.First(a => a.FieldId == fieldB.Id);

        Assert.Equal(60m, allocA.SharePercent);
        Assert.Equal(40m, allocB.SharePercent);
        Assert.Equal(162m, allocA.AllocatedNetOilKg); // 60% of 270 kg
        Assert.Equal(108m, allocB.AllocatedNetOilKg); // 40% of 270 kg
    }
}
