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

    [Fact]
    public async Task SavedSeasonMills_Aggregate_Into_ByMill_Analytics()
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

        var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(Name: "Ράχη", TotalTreeCount: 60)));
        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));

        var millA = await mediator.Send(new CreateSeasonMillCommand(season.Id, new UpsertSeasonMillPayload(
            Name: "Ελαιοτριβείο Α",
            Location: "Χανιά",
            DefaultPaymentMethod: MillPaymentMethod.OilRetention,
            DefaultRetainedPercent: 10m)));

        var millB = await mediator.Send(new CreateSeasonMillCommand(season.Id, new UpsertSeasonMillPayload(
            Name: "Συνεταιρισμός Β",
            DefaultPaymentMethod: MillPaymentMethod.Cash,
            DefaultCashRatePerKgOlives: 0.15m,
            DefaultCashVatRate: 13m)));

        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 12, 1),
            MillName: null,
            OlivesWeightKg: 1000m,
            OilProducedKg: 200m,
            PaymentMethod: MillPaymentMethod.OilRetention,
            MillRetainedPercent: 10m,
            AcidityPercent: 0.40m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(field.Id)],
            SeasonMillId: millA.Id)));

        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 12, 5),
            MillName: null,
            OlivesWeightKg: 1000m,
            OilProducedKg: 240m,
            PaymentMethod: MillPaymentMethod.OilRetention,
            MillRetainedPercent: 10m,
            AcidityPercent: 0.20m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(field.Id)],
            SeasonMillId: millA.Id)));

        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 12, 8),
            MillName: null,
            OlivesWeightKg: 500m,
            OilProducedKg: 110m,
            PaymentMethod: MillPaymentMethod.Cash,
            MillCashFeeNet: 75m,
            MillCashVatAmount: 9.75m,
            AcidityPercent: 0.30m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(field.Id)],
            SeasonMillId: millB.Id)));

        var dash = await mediator.Send(new GetSeasonAnalyticsQuery(season.Id));
        Assert.Equal(2, dash.ByMill.Count);

        var statsA = dash.ByMill.First(m => m.SeasonMillId == millA.Id);
        Assert.Equal("Ελαιοτριβείο Α", statsA.MillName);
        Assert.Equal(2, statsA.BatchesCount);
        Assert.Equal(2000m, statsA.OlivesPressedKg);
        Assert.Equal(396m, statsA.NetOilKg);
        Assert.Equal(22.00m, statsA.AverageYieldPercent);
        Assert.Equal(0.30m, statsA.AverageAcidityPercent);
        Assert.Equal(0.20m, statsA.BestAcidityPercent);
        Assert.Equal(44m, statsA.MillRetainedOilKg);

        var statsB = dash.ByMill.First(m => m.SeasonMillId == millB.Id);
        Assert.Equal("Συνεταιρισμός Β", statsB.MillName);
        Assert.Equal(84.75m, statsB.MillCashFees);
    }

    [Fact]
    public async Task RentOil_And_Misaka_Fields_Compute_GrowerNetShare_And_BreakEven_Accurately()
    {
        var userId = Guid.NewGuid();
        var partnerId = Guid.NewGuid();
        using var sp = Build(userId);
        using var scope = sp.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.UserProfiles.Add(new UserProfile { Id = userId, Email = "a@ventema.gr", DisplayName = "Grower" });
        await db.SaveChangesAsync();

        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));

        // Field 1: RentedOilPerTree — 100 trees × 2 kg/tree = 200 kg oil rent
        var rentedField = new Field
        {
            OwnerId = userId,
            Name = "Νοικιασμένο Ελαιώνα",
            TotalTreeCount = 100,
            OwnershipType = FieldOwnershipType.RentedOilPerTree,
            RentOilKgPerTree = 2m
        };

        // Field 2: Misaka — 50% oil share, 50% expense share to partner
        var misakaField = new Field
        {
            OwnerId = userId,
            Name = "Μισακά Κτήμα",
            TotalTreeCount = 80,
            OwnershipType = FieldOwnershipType.Misaka,
            Stakeholders =
            [
                new FieldStakeholder
                {
                    UserId = partnerId,
                    ExternalName = "Συνεργάτης",
                    AccessRole = FieldAccessRole.Viewer,
                    RelationshipType = StakeholderRelationship.CoOwner,
                    NetOilSharePercent = 50m,
                    ExpenseSharePercent = 50m
                }
            ]
        };

        db.Fields.AddRange(rentedField, misakaField);
        await db.SaveChangesAsync();

        // Rented field: 500 kg net oil, 300 EUR cash expenses (200 labor + 100 mill fee)
        // Grower keeps 500 - 200 = 300 kg; break-even = 300 / 300 = 1.00 EUR/kg
        await mediator.Send(new CreateHarvestLogCommand(season.Id, new UpsertHarvestLogPayload(
            FieldId: rentedField.Id,
            HarvestDate: new DateOnly(2026, 11, 15),
            ContainerCount: 50m,
            UnitWeightKg: 50m,
            HasPaidWorkers: true,
            PaidWorkerDays: 4m,
            LaborTotalCost: 200m)));

        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 11, 20),
            MillName: "Mill 1",
            OlivesWeightKg: 2500m,
            OilProducedKg: 500m,
            PaymentMethod: MillPaymentMethod.Cash,
            MillCashFeeNet: 100m,
            MillCashVatAmount: 0m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(rentedField.Id)])));

        // Misaka field: 400 kg net oil, 200 EUR cash expenses (mill fee)
        // Grower gets 50% oil = 200 kg, 50% expenses = 100 EUR; break-even = 100 / 200 = 0.50 EUR/kg
        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 11, 22),
            MillName: "Mill 2",
            OlivesWeightKg: 2000m,
            OilProducedKg: 400m,
            PaymentMethod: MillPaymentMethod.Cash,
            MillCashFeeNet: 200m,
            MillCashVatAmount: 0m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(misakaField.Id)])));

        // Sale of 100 kg from Misaka field at 6 EUR/kg = 600 EUR net (grower's 50% share = 50 kg sold, 300 EUR net)
        await mediator.Send(new CreateOilSaleCommand(season.Id, new UpsertOilSalePayload(
            SaleDate: new DateOnly(2026, 12, 1),
            QuantityOilKg: 100m,
            PricePerKgNet: 6m,
            FieldId: misakaField.Id)));

        var dash = await mediator.Send(new GetSeasonAnalyticsQuery(season.Id, 50m));

        // Field-level checks
        var rentedDto = dash.Fields.First(f => f.FieldId == rentedField.Id);
        Assert.Equal(200m, rentedDto.RentOilPaidKg);
        Assert.Equal(500m, rentedDto.NetOilKg);
        Assert.Equal(300m, rentedDto.YourNetOilKg);
        Assert.Equal(300m, rentedDto.YourCashExpenses);
        Assert.Equal(1.00m, rentedDto.YourCashBreakEvenPerKgOil);

        var misakaDto = dash.Fields.First(f => f.FieldId == misakaField.Id);
        Assert.Equal(50m, misakaDto.YourOilSharePercent);
        Assert.Equal(50m, misakaDto.YourExpenseSharePercent);
        Assert.Equal(400m, misakaDto.NetOilKg);
        Assert.Equal(200m, misakaDto.YourNetOilKg);
        Assert.Equal(100m, misakaDto.YourCashExpenses);
        Assert.Equal(0.50m, misakaDto.YourCashBreakEvenPerKgOil);

        // Dashboard-level checks
        Assert.Equal(900m, dash.TotalNetOilKg);
        Assert.Equal(200m, dash.TotalOilRentPaidKg);
        Assert.Equal(200m, dash.TotalMisakaPartnerOilKg);
        Assert.Equal(500m, dash.YourNetOilShareKg); // 300 + 200
        Assert.Equal(400m, dash.YourCashExpenses); // 300 + 100
        Assert.Equal(0.80m, dash.YourCashBreakEvenPerKgOil); // 400 / 500
        Assert.Equal(450m, dash.YourRemainingUnsoldOilKg); // 500 - 50
        Assert.Equal(-100m, dash.YourRealizedNetProfit); // 300 rev - 400 exp
    }
}
