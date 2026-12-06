using Ventema.Domain.Common;
using Ventema.Domain.Enums;

namespace Ventema.Domain.Entities;

public class HarvestSeason : BaseAuditableEntity
{
    public Guid OwnerId { get; set; }
    public UserProfile Owner { get; set; } = null!;

    /// <summary>Season label, e.g. "2026-2027"</summary>
    public string Name { get; set; } = string.Empty;
    public int StartYear { get; set; }
    public int EndYear { get; set; }
    public SeasonStatus Status { get; set; } = SeasonStatus.Active;
    public string? Notes { get; set; }

    public ICollection<SeasonFieldPlan> FieldPlans { get; set; } = new List<SeasonFieldPlan>();
    public ICollection<HarvestLog> HarvestLogs { get; set; } = new List<HarvestLog>();
    public ICollection<MillBatch> MillBatches { get; set; } = new List<MillBatch>();
    public ICollection<SeasonMill> Mills { get; set; } = new List<SeasonMill>();
    public ICollection<FieldCareLog> CareLogs { get; set; } = new List<FieldCareLog>();
    public ICollection<WaterLog> WaterLogs { get; set; } = new List<WaterLog>();
    public ICollection<OilSale> OilSales { get; set; } = new List<OilSale>();
}

public class SeasonFieldPlan : BaseAuditableEntity
{
    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public int PriorityOrder { get; set; }
    public DateOnly? PlannedStartDate { get; set; }
    public FieldPlanStatus Status { get; set; } = FieldPlanStatus.Planned;
    public decimal? EstimatedSacks { get; set; }
    public string? Notes { get; set; }
}

public class HarvestLog : BaseAuditableEntity
{
    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public Guid SeasonId { get; set; }
    public HarvestSeason Season { get; set; } = null!;

    public Guid LoggedByUserId { get; set; }
    public UserProfile LoggedByUser { get; set; } = null!;

    public DateOnly HarvestDate { get; set; }
    public string? CrewName { get; set; }

    public HarvestContainerType ContainerType { get; set; } = HarvestContainerType.Sack;
    public decimal ContainerCount { get; set; }
    public decimal? UnitWeightKg { get; set; }
    public decimal? EstimatedTotalKg { get; set; }

    public int DaysCount { get; set; } = 1;
    public int? WorkersCount { get; set; }
    public bool HasPaidWorkers { get; set; }
    public decimal? PaidWorkerDays { get; set; }
    public decimal? LaborTotalCost { get; set; }
    public decimal? UnpaidFamilyWorkerDays { get; set; }

    public string? Notes { get; set; }

    public void CalculateEstimatedWeight()
    {
        if (UnitWeightKg is > 0 && ContainerCount > 0)
        {
            EstimatedTotalKg = Math.Round(ContainerCount * UnitWeightKg.Value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
