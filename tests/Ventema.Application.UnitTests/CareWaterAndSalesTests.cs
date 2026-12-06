using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Ventema.Application;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Care;
using Ventema.Application.Features.Fields;
using Ventema.Application.Features.Mill;
using Ventema.Application.Features.Sales;
using Ventema.Application.Features.Seasons;
using Ventema.Application.Features.Water;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;
using Ventema.Infrastructure.Persistence;
using Xunit;

namespace Ventema.Application.UnitTests;

public class CareWaterAndSalesTests
{
    private sealed class TestUserContext(Guid userId) : ICurrentUserService
    {
        public Guid? UserId { get; set; } = userId;
        public string? Email => "pro@ventema.gr";
        public bool IsAuthenticated => true;
    }

    private sealed class EmptyWeatherService : IWeatherForecastService
    {
        public Task<IReadOnlyList<DailyForecastDto>> GetSevenDayForecastAsync(
            double latitude,
            double longitude,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DailyForecastDto>>([]);
    }

    private static ServiceProvider Build(Guid userId)
    {
        var dbName = $"sales_{Guid.NewGuid():N}";
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddSingleton<ICurrentUserService>(new TestUserContext(userId));
        services.AddSingleton<IWeatherForecastService>(new EmptyWeatherService());
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task CareLogs_AutoIrrigatedVolume_And_VatAwareOilSales_Compute_Accurately()
    {
        var userId = Guid.CreateVersion7();
        var dbName = $"phase4_e2e_{Guid.NewGuid():N}";

        var services = new ServiceCollection();
        services.AddApplication();
        services.AddDbContext<ApplicationDbContext>(opts => opts.UseInMemoryDatabase(dbName));
        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());
        services.AddSingleton<ICurrentUserService>(new TestUserContext(userId));
        services.AddSingleton<IWeatherForecastService>(new EmptyWeatherService());

        await using var provider = services.BuildServiceProvider();

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile
            {
                Id = userId,
                Email = "pro@ventema.gr",
                DisplayName = "Επαγγελματίας Αγρότης",
                TaxRegime = ProducerTaxRegime.StandardRegime,
                DefaultVatRate = 0m // Should suggest 13% from StandardRegime
            });
            await db.SaveChangesAsync();
        }

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        // 1. Create Irrigated Field with 100 trees, 4 limiters/tree @ 4 L/h
        var field = await mediator.Send(new CreateFieldCommand(new UpsertFieldPayload(
            Name: "Λιβάδι",
            AreaStremmata: 4.0m,
            TotalTreeCount: 100,
            HasIrrigation: true,
            IrrigationMethod: IrrigationMethod.Drip,
            HasLimiters: true,
            LimiterType: LimiterType.PressureCompensating,
            LimiterFlowLph: 4m,
            LimitersPerTree: 4)));

        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));

        // 2. Log Field Care: Fertilizer, Pest Spray, Mechanical Tillage (Καλλιεργητής), and Pruning
        await mediator.Send(new CreateFieldCareLogCommand(season.Id, new UpsertFieldCareLogPayload(
            FieldId: field.Id,
            Category: CareCategory.Fertilizer,
            PerformedAt: new DateOnly(2026, 2, 15),
            ProductName: "11-15-15 + B",
            QuantityApplied: 250m,
            QuantityUnit: "kg",
            NetCost: 200m,
            VatRate: 6m)));

        await mediator.Send(new CreateFieldCareLogCommand(season.Id, new UpsertFieldCareLogPayload(
            FieldId: field.Id,
            Category: CareCategory.PestSpray,
            PerformedAt: new DateOnly(2026, 7, 10),
            ProductName: "Χαλκός / Δολωματικός",
            TargetPestOrPurpose: "Δάκος & Κυκλοκόνιο",
            QuantityApplied: 2m,
            QuantityUnit: "L",
            NetCost: 80m,
            VatRate: 6m)));

        await mediator.Send(new CreateFieldCareLogCommand(season.Id, new UpsertFieldCareLogPayload(
            FieldId: field.Id,
            Category: CareCategory.MechanicalTillage,
            TillageSubType: TillageSubType.Kaliergitis,
            PerformedAt: new DateOnly(2026, 4, 5),
            NetCost: 120m,
            VatRate: 24m)));

        await mediator.Send(new CreateFieldCareLogCommand(season.Id, new UpsertFieldCareLogPayload(
            FieldId: field.Id,
            Category: CareCategory.Pruning,
            PerformedAt: new DateOnly(2026, 3, 1),
            LaborDays: 3m,
            NetCost: 180m,
            VatRate: 0m)));

        var careOverview = await mediator.Send(new GetSeasonCareLogsQuery(season.Id));
        Assert.Equal(580m, careOverview.TotalNetCost);
        // VAT: 12 + 4.8 + 28.8 + 0 = 45.6
        Assert.Equal(45.60m, careOverview.TotalVatAmount);
        Assert.Equal(625.60m, careOverview.TotalGrossCost);
        Assert.Equal(148.80m, careOverview.TillageTotalCost);

        // 3. Water Logs: 5 hours irrigation -> auto-computed m³ = 100 * 4 * 4 * 5 / 1000 = 8.00 m³!
        var irrigation = await mediator.Send(new CreateWaterLogCommand(season.Id, new UpsertWaterLogPayload(
            FieldId: field.Id,
            SourceType: WaterSourceType.Irrigation,
            Date: new DateOnly(2026, 8, 1),
            DurationHours: 5m,
            Cost: 15m)));

        Assert.Equal(8.00m, irrigation.WaterVolumeCubicMeters);

        await mediator.Send(new CreateWaterLogCommand(season.Id, new UpsertWaterLogPayload(
            FieldId: field.Id,
            SourceType: WaterSourceType.Rainfall,
            Date: new DateOnly(2026, 10, 20),
            RainfallMm: 32m,
            Notes: "Πρώτη φθινοπωρινή βροχή")));

        var waterOverview = await mediator.Send(new GetSeasonWaterLogsQuery(season.Id));
        Assert.Equal(8.00m, waterOverview.TotalIrrigatedCubicMeters);
        Assert.Equal(32m, waterOverview.TotalRainfallMm);

        // 4. Mill Batch (400 kg net oil) + Oil Sale of 250 kg @ 7.80 €/kg with StandardRegime VAT auto-prefill (13%)
        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            MillDate: new DateOnly(2026, 12, 10),
            MillName: "Αγροτικός Συνεταιρισμός",
            OlivesWeightKg: 2000m,
            OilProducedKg: 440m,
            PaymentMethod: MillPaymentMethod.OilRetention,
            MillRetainedOilKg: 40m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(field.Id)])));

        var sale = await mediator.Send(new CreateOilSaleCommand(season.Id, new UpsertOilSalePayload(
            SaleDate: new DateOnly(2026, 12, 18),
            QuantityOilKg: 250m,
            PricePerKgNet: 7.80m,
            BuyerType: OilBuyerType.Wholesale,
            BuyerName: "Έμπορος Τυποποίησης",
            FieldId: field.Id,
            IncludesVat: true,
            VatRate: null))); // Should auto-resolve to 13% from StandardRegime!

        Assert.Equal(13m, sale.VatRate);
        Assert.Equal(1950.00m, sale.SubtotalNet);
        Assert.Equal(253.50m, sale.VatAmount);
        Assert.Equal(2203.50m, sale.TotalGross);

        var salesOverview = await mediator.Send(new GetSeasonOilSalesQuery(season.Id));
        Assert.Equal(400m, salesOverview.TotalNetOilProducedKg);
        Assert.Equal(250m, salesOverview.TotalOilSoldKg);
        Assert.Equal(150m, salesOverview.RemainingUnsoldOilKg); // 400 - 250 = 150 kg unsold stock!
    }

    [Fact]
    public async Task Cannot_Sell_More_Than_Unsold_Oil_And_Can_Track_Rent_And_Misaka_Deliveries()
    {
        var userId = Guid.CreateVersion7();
        await using var provider = Build(userId);

        using (var seed = provider.CreateScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.UserProfiles.Add(new UserProfile { Id = userId, Email = "g@ventema.gr", DisplayName = "Grower" });
            await db.SaveChangesAsync();
        }

        using var scope = provider.CreateScope();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();
        var dbCtx = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Field 1: RentedOilPerTree (100 trees * 1.5 kg = 150 kg rent)
        var rentedField = new Field
        {
            OwnerId = userId,
            Name = "Νοικιασμένο",
            TotalTreeCount = 100,
            OwnershipType = FieldOwnershipType.RentedOilPerTree,
            RentOilKgPerTree = 1.5m
        };

        // Field 2: Misaka (50% partner share)
        var misakaField = new Field
        {
            OwnerId = userId,
            Name = "Μισακά",
            TotalTreeCount = 60,
            OwnershipType = FieldOwnershipType.Misaka,
            Stakeholders =
            [
                new FieldStakeholder
                {
                    ExternalName = "Συνεργάτης",
                    AccessRole = FieldAccessRole.Viewer,
                    RelationshipType = StakeholderRelationship.CoOwner,
                    NetOilSharePercent = 50m,
                    ExpenseSharePercent = 50m
                }
            ]
        };

        dbCtx.Fields.AddRange(rentedField, misakaField);
        await dbCtx.SaveChangesAsync();

        var season = await mediator.Send(new CreateHarvestSeasonCommand(2026));

        // Rented field produces 350 kg net -> your share = 350 - 150 = 200 kg
        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            new DateOnly(2026, 11, 20), "Mill A", 1750m, 350m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(rentedField.Id)])));

        // Misaka field produces 200 kg net -> your share = 100 kg, partner = 100 kg
        await mediator.Send(new CreateMillBatchCommand(season.Id, new UpsertMillBatchPayload(
            new DateOnly(2026, 11, 22), "Mill B", 1000m, 200m,
            AllocationMode: MillAllocationMode.SingleField,
            FieldAllocations: [new MillFieldAllocationInput(misakaField.Id)])));

        // Trying to sell 250 kg from rentedField (only 200 kg yours) should fail with ConflictException
        await Assert.ThrowsAsync<Ventema.Application.Common.Exceptions.ConflictException>(() =>
            mediator.Send(new CreateOilSaleCommand(season.Id, new UpsertOilSalePayload(
                new DateOnly(2026, 12, 1), 250m, 7m, FieldId: rentedField.Id))));

        // Selling 200 kg from rentedField succeeds
        await mediator.Send(new CreateOilSaleCommand(season.Id, new UpsertOilSalePayload(
            new DateOnly(2026, 12, 1), 200m, 7m, FieldId: rentedField.Id)));

        // Mark oil rent (150 kg) and misaka partner oil (100 kg) as delivered
        var rentDist = await mediator.Send(new CreateOilDistributionCommand(season.Id, new CreateOilDistributionPayload(
            rentedField.Id, OilDistributionType.OilRent, new DateOnly(2026, 12, 2), 150m, RecipientName: "Ιδιοκτήτης")));

        var misakaDist = await mediator.Send(new CreateOilDistributionCommand(season.Id, new CreateOilDistributionPayload(
            misakaField.Id, OilDistributionType.MisakaShare, new DateOnly(2026, 12, 2), 100m, RecipientName: "Συνεργάτης")));

        var overview = await mediator.Send(new GetSeasonOilSalesQuery(season.Id));
        Assert.Equal(550m, overview.TotalNetOilProducedKg);
        Assert.Equal(300m, overview.YourNetOilKg);
        Assert.Equal(100m, overview.YourRemainingUnsoldOilKg);
        Assert.Equal(150m, overview.OilRentOwedKg);
        Assert.Equal(150m, overview.OilRentDeliveredKg);
        Assert.Equal(100m, overview.MisakaPartnerOilOwedKg);
        Assert.Equal(100m, overview.MisakaPartnerOilDeliveredKg);
        Assert.Equal(2, overview.Distributions.Count);
        Assert.All(overview.Obligations, o => Assert.Equal(0m, o.PendingOilKg));

        // Undo rent distribution
        await mediator.Send(new DeleteOilDistributionCommand(season.Id, rentDist.Id));
        var afterUndo = await mediator.Send(new GetSeasonOilSalesQuery(season.Id));
        Assert.Equal(0m, afterUndo.OilRentDeliveredKg);
        Assert.Single(afterUndo.Distributions);
        Assert.Equal(misakaDist.Id, afterUndo.Distributions[0].Id);
    }
}
