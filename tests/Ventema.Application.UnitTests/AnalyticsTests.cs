using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ventema.Application;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Analytics;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Harvests;
using Ventema.Application.Features.Mill;
using Ventema.Application.Features.Sales;
using Ventema.Application.Features.Seasons;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;
using Ventema.Infrastructure.Persistence;
using Xunit;

namespace Ventema.Application.UnitTests;

public class AnalyticsTests
{
    private sealed class TestUser(Guid id) : ICurrentUserService
    {
        public Guid? UserId => id;
        public string? Email => "a@ventema.gr";
        public bool IsAuthenticated => true;
    }

    private sealed class NoWeather : IWeatherForecastService
    {
        public Task<IReadOnlyList<DailyForecastDto>> GetSevenDayForecastAsync(
            double latitude, double longitude, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DailyForecastDto>>([]);
    }

    private static ServiceProvider Build(Guid userId)
    {
        var dbName = $"analytics_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddSingleton<ICurrentUserService>(new TestUser(userId));
        services.AddSingleton<IWeatherForecastService>(new NoWeather());
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Analytics_Computes_Yield_BreakEven_Completeness_And_Settlement_Split()
    {
        var userId = Guid.CreateVersion7();
        await using var provider = Build(userId);

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = userId, Email = "a@ventema.gr", DisplayName = "Manager" });
            await db.SaveChangesAsync();
        }

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Καμίνια", AreaStremmata: 5m, TotalTreeCount: 100)));

        await mediator.Send(new AddFieldStakeholderCommand(
            field.Id, "Απών Ιδιοκτήτης", null,
            FieldAccessRole.Viewer, StakeholderRelationship.Owner,
            NetOilSharePercent: 50m, ExpenseSharePercent: 0m));

        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));

        await mediator.Send(new CreateHarvestLogCommand(season.Id, new UpsertHarvestLogPayload(
            FieldId: field.Id, HarvestDate: new DateOnly(2026, 11, 20),
            ContainerCount: 20m, UnitWeightKg: 50m,
            HasPaidWorkers: true, PaidWorkerDays: 4m, LaborTotalCost: 200m,
            UnpaidFamilyWorkerDays: 2m)));

        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 11, 25),
            MillName: "Mill",
            OlivesWeightKg: 1000m,
            OilProducedKg: 200m,
            MillRetainedOilKg: 20m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(field.Id)])));

        await mediator.Send(new CreateOilSaleCommand(season.Id, new UpsertOilSalePayload(
            SaleDate: new DateOnly(2026, 12, 1),
            QuantityOilKg: 100m, PricePerKgNet: 8m, FieldId: field.Id)));

        var dash = await mediator.Send(new GetSeasonAnalyticsQuery(season.Id, 50m));

        Assert.Equal(20.00m, dash.OverallExtractionYieldPercent);
        Assert.Equal(180m, dash.TotalNetOilKg);
        Assert.Equal(200m, dash.Expenses.TotalCashExpenses);
        Assert.Equal(100m, dash.Expenses.ImputedFamilyLaborCost);
        Assert.Equal(1.11m, dash.OverallCashBreakEvenPerKgOil);
        Assert.Equal(1.67m, dash.OverallEconomicBreakEvenPerKgOil);
        Assert.Equal(600m, dash.RealizedCashNetProfit);
        Assert.Equal(80m, dash.RemainingUnsoldOilKg);

        // Dimensions 20 + Harvest 25 + Mill 25 + Sales 10 = 80; care & water missing
        Assert.Equal(80, dash.OverallCompletenessPercent);
        Assert.Contains("ADD_CARE_LOGS", dash.MissingHintCodes);
        Assert.Contains("ADD_WATER_LOGS", dash.MissingHintCodes);

        var f = dash.Fields.Single();
        Assert.Equal(1.8m, f.NetOilKgPerTree);
        Assert.Equal(36m, f.NetOilKgPerStremma);

        var report = await mediator.Send(new GetFieldSettlementReportQuery(season.Id, field.Id));
        Assert.True(report.SharesAreComplete);
        var owner = report.Parties.Single(p => p.IsOwner);
        var absentee = report.Parties.Single(p => !p.IsOwner);

        Assert.Equal(50m, owner.OilSharePercent);
        Assert.Equal(100m, owner.ExpenseSharePercent);
        Assert.Equal(90m, absentee.OilEntitlementKg);
        Assert.Equal(400m, absentee.SalesRevenueShareNet);
        Assert.Equal(0m, absentee.ExpenseShareAmount);
        Assert.Equal(200m, owner.ExpenseShareAmount);
    }

    [Fact]
    public async Task Trends_Detect_AlternateBearing_Across_Seasons()
    {
        var userId = Guid.CreateVersion7();
        await using var provider = Build(userId);

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = userId, Email = "a@ventema.gr", DisplayName = "G" });
            await db.SaveChangesAsync();
        }

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(Name: "F", TotalTreeCount: 50)));

        // Net oil per season: 100 -> 40 -> 120 (swings -60% then +200%)
        var oilBySeason = new[] { (2023, 100m), (2024, 40m), (2025, 120m) };
        foreach (var (year, netOil) in oilBySeason)
        {
            var season = await mediator.Send(new CreateHarvestSeasonCommand(year));
            await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
                MillDate: new DateOnly(year, 12, 1),
                MillName: null,
                OlivesWeightKg: 1000m,
                OilProducedKg: netOil,
                AllocationMode: MillAllocationMode.SingleField,
                FieldAllocations: [new MillFieldAllocationInput(field.Id)])));
        }

        var trends = await mediator.Send(new GetMultiSeasonTrendsQuery());
        Assert.Equal(3, trends.Seasons.Count);
        Assert.True(trends.AlternateBearingPatternDetected);
        Assert.Equal(-60m, trends.Seasons[1].NetOilKgChangePercent);
        Assert.True(trends.Seasons[1].AlternateBearingSwing);
        Assert.True(trends.Seasons[2].AlternateBearingSwing);
    }
}
