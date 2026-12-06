using Ventema.Domain.Common;
using Ventema.Domain.Enums;

namespace Ventema.Domain.Entities;

public class FieldCareLog : BaseAuditableEntity
{
    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public CareCategory Category { get; set; }
    public TillageSubType TillageSubType { get; set; } = TillageSubType.None;
    public DateOnly PerformedAt { get; set; }

    public string? ProductName { get; set; }
    public string? TargetPestOrPurpose { get; set; }
    public decimal? QuantityApplied { get; set; }
    public string? QuantityUnit { get; set; }

    public decimal? LaborDays { get; set; }
    public decimal NetCost { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalCost { get; set; }

    public string? Notes { get; set; }
}

public class WaterLog : BaseAuditableEntity
{
    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public WaterSourceType SourceType { get; set; } = WaterSourceType.Irrigation;
    public DateOnly Date { get; set; }

    public decimal? DurationHours { get; set; }
    public decimal? WaterVolumeCubicMeters { get; set; }
    public decimal? RainfallMm { get; set; }
    public decimal? Cost { get; set; }
    public string? Notes { get; set; }
}

public class OilSale : BaseAuditableEntity
{
    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public Guid? FieldId { get; set; }
    public Field? Field { get; set; }

    public DateOnly SaleDate { get; set; }
    public OilBuyerType BuyerType { get; set; } = OilBuyerType.Wholesale;
    public string? BuyerName { get; set; }

    public decimal QuantityOilKg { get; set; }
    public decimal PricePerKgNet { get; set; }
    public decimal SubtotalNet { get; set; }

    public bool IncludesVat { get; set; }
    public decimal VatRate { get; set; }
    public decimal VatAmount { get; set; }
    public decimal TotalGross { get; set; }

    public string? Notes { get; set; }

    public void RecalculateAmounts()
    {
        SubtotalNet = Math.Round(QuantityOilKg * PricePerKgNet, 2, MidpointRounding.AwayFromZero);
        VatAmount = IncludesVat && VatRate > 0
            ? Math.Round(SubtotalNet * (VatRate / 100m), 2, MidpointRounding.AwayFromZero)
            : 0m;
        TotalGross = SubtotalNet + VatAmount;
    }
}

public class OilDistribution : BaseAuditableEntity
{
    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public OilDistributionType DistributionType { get; set; }
    public Guid? StakeholderId { get; set; }
    public string? RecipientName { get; set; }
    public DateOnly DeliveryDate { get; set; }
    public decimal QuantityOilKg { get; set; }
    public string? Notes { get; set; }
}
