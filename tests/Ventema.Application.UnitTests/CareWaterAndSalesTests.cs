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
}
