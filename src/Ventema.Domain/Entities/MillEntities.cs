using Ventema.Domain.Common;
using Ventema.Domain.Enums;

namespace Ventema.Domain.Entities;

public class SeasonMill : BaseAuditableEntity
{
    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }

    public MillPaymentMethod DefaultPaymentMethod { get; set; } = MillPaymentMethod.OilRetention;
    public decimal? DefaultRetainedPercent { get; set; }
    public decimal? DefaultCashRatePerKgOlives { get; set; }
    public decimal DefaultCashVatRate { get; set; } = 13m;
    public ExtractionTemperatureClass DefaultExtractionTempClass { get; set; } = ExtractionTemperatureClass.ColdExtraction;
    public string? Notes { get; set; }

    public ICollection<MillBatch> Batches { get; set; } = new List<MillBatch>();
}

public class MillBatch : BaseAuditableEntity
{
    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public Guid? SeasonMillId { get; set; }
    public SeasonMill? SeasonMill { get; set; }

    public Guid CreatedByUserId { get; set; }
    public UserProfile CreatedByUser { get; set; } = null!;

    public DateOnly MillDate { get; set; }
    public string? MillName { get; set; }

    public decimal OlivesWeightKg { get; set; }
    public decimal OilProducedKg { get; set; }
    public decimal YieldPercent { get; set; }

    public MillPaymentMethod PaymentMethod { get; set; } = MillPaymentMethod.OilRetention;
    public decimal MillRetainedOilKg { get; set; }
    public decimal? MillRetainedPercent { get; set; }
    public decimal MillCashFeeNet { get; set; }
    public decimal MillCashVatAmount { get; set; }
    public decimal MillCashFeeTotal { get; set; }

    public decimal NetOilReceivedKg { get; set; }

    public OilQualityGrade QualityGrade { get; set; } = OilQualityGrade.Unknown;
    public decimal? AcidityPercent { get; set; }
    public ExtractionTemperatureClass ExtractionTempClass { get; set; } = ExtractionTemperatureClass.ColdExtraction;
    public decimal? ExtractionTempCelsius { get; set; }

    public MillAllocationMode AllocationMode { get; set; } = MillAllocationMode.SingleField;
    public string? Notes { get; set; }

    public ICollection<MillBatchField> FieldAllocations { get; set; } = new List<MillBatchField>();

    public void RecalculateTotals()
    {
        YieldPercent = OlivesWeightKg > 0
            ? Math.Round(OilProducedKg / OlivesWeightKg * 100m, 2, MidpointRounding.AwayFromZero)
            : 0m;

        // When the mill keeps a percentage, the retained kilos are always derived from it (never typed in).
        if (MillRetainedPercent.HasValue)
        {
            MillRetainedOilKg = Math.Round(OilProducedKg * (MillRetainedPercent.Value / 100m), 2, MidpointRounding.AwayFromZero);
        }

        NetOilReceivedKg = Math.Max(0m, OilProducedKg - MillRetainedOilKg);
        MillCashFeeTotal = MillCashFeeNet + MillCashVatAmount;
    }
}

public class MillBatchField : BaseAuditableEntity
{
    public Guid MillBatchId { get; set; }
    public MillBatch MillBatch { get; set; } = null!;

    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public decimal SharePercent { get; set; }
    public decimal AllocatedOlivesKg { get; set; }
    public decimal AllocatedGrossOilKg { get; set; }
    public decimal AllocatedNetOilKg { get; set; }
    public decimal AllocatedCashFee { get; set; }
}
