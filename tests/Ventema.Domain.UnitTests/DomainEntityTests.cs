using Ventema.Domain.Common;
using Ventema.Domain.Entities;
using Ventema.Domain.Enums;
using Xunit;

namespace Ventema.Domain.UnitTests;

public class DomainEntityTests
{
    [Fact]
    public void BaseEntity_Generates_UuidVersion7_ByDefault()
    {
        var field1 = new Field { Name = "Πέρα Μεριά" };
        var field2 = new Field { Name = "Ράχη" };

        Assert.NotEqual(Guid.Empty, field1.Id);
        Assert.Equal(7, field1.Id.Version);
        Assert.Equal(7, field2.Id.Version);
        Assert.NotEqual(field1.Id, field2.Id);
    }

    [Fact]
    public void OliveUnits_Converts_Kg_Liters_Tins_And_Stremmata_Accurately()
    {
        // 160 kg of oil = 10 standard 16 kg tins, ~174.67 L
        Assert.Equal(10m, OliveUnits.OilKgToTins(160m));
        Assert.Equal(174.67m, OliveUnits.OilKgToLiters(160m));
        Assert.Equal(91.6m, OliveUnits.OilLitersToKg(100m));
        Assert.Equal(4.25m, OliveUnits.SquareMetersToStremmata(4250m));
    }

    [Fact]
    public void MillBatch_RecalculateTotals_Computes_Yield_Retention_And_NetOil()
    {
        var batch = new MillBatch
        {
            OlivesWeightKg = 1000m,
            OilProducedKg = 220m,
            PaymentMethod = MillPaymentMethod.Mixed,
            MillRetainedPercent = 10m,
            MillCashFeeNet = 25m,
            MillCashVatAmount = 6m
        };

        batch.RecalculateTotals();

        Assert.Equal(22.00m, batch.YieldPercent);
        Assert.Equal(22.00m, batch.MillRetainedOilKg);
        Assert.Equal(198.00m, batch.NetOilReceivedKg);
        Assert.Equal(31.00m, batch.MillCashFeeTotal);
    }

    [Theory]
    [InlineData(ProducerTaxRegime.Private, 0, 0)]
    [InlineData(ProducerTaxRegime.SpecialRegime, 0, 6)]
    [InlineData(ProducerTaxRegime.StandardRegime, 0, 13)]
    [InlineData(ProducerTaxRegime.StandardRegime, 24, 24)]
    public void UserProfile_GetSuggestedVatRate_Respects_GreekTaxRegimes(
        ProducerTaxRegime regime,
        decimal customRate,
        decimal expected)
    {
        var profile = new UserProfile
        {
            TaxRegime = regime,
            DefaultVatRate = customRate
        };

        Assert.Equal(expected, profile.GetSuggestedVatRate());
    }

    [Fact]
    public void HarvestLog_And_OilSale_Compute_Weights_And_Vat_Amounts()
    {
        var harvest = new HarvestLog
        {
            ContainerType = HarvestContainerType.Sack,
            ContainerCount = 20m,
            UnitWeightKg = 45m
        };
        harvest.CalculateEstimatedWeight();
        Assert.Equal(900m, harvest.EstimatedTotalKg);

        var sale = new OilSale
        {
            QuantityOilKg = 100m,
            PricePerKgNet = 8.50m,
            IncludesVat = true,
            VatRate = 13m
        };
        sale.RecalculateAmounts();

        Assert.Equal(850.00m, sale.SubtotalNet);
        Assert.Equal(110.50m, sale.VatAmount);
        Assert.Equal(960.50m, sale.TotalGross);
    }
}
