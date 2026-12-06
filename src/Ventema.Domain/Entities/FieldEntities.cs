using Ventema.Domain.Common;
using Ventema.Domain.Enums;

namespace Ventema.Domain.Entities;

public class Field : BaseAuditableEntity
{
    public Guid OwnerId { get; set; }
    public UserProfile Owner { get; set; } = null!;

    /// <summary>Traditional local field/area name (τοπωνύμιο), e.g. "Πέρα Μεριά"</summary>
    public string Name { get; set; } = string.Empty;

    public FieldOwnershipType OwnershipType { get; set; } = FieldOwnershipType.Owned;
    public decimal? AnnualRentCash { get; set; }
    public decimal? RentOilKgPerTree { get; set; }
    public string? LandlordName { get; set; }

    /// <summary>Field size in Greek στρέμματα (1 στρέμμα = 1,000 m²)</summary>
    public decimal? AreaStremmata { get; set; }
    public bool IsAreaFromPolygon { get; set; }

    public double? PinLatitude { get; set; }
    public double? PinLongitude { get; set; }
    public string? BoundaryGeoJson { get; set; }

    public int? TotalTreeCount { get; set; }
    public TreeAgeBracket PrimaryAgeBracket { get; set; } = TreeAgeBracket.Unknown;
    public int? ApproximateAgeYears { get; set; }
    public string? PrimaryVariety { get; set; }

    public TerrainType TerrainType { get; set; } = TerrainType.Unknown;
    public SoilType SoilType { get; set; } = SoilType.Unknown;
    public string? SoilNotes { get; set; }

    // Accessibility & Rain Safety
    public RoadAccessType RoadAccessType { get; set; } = RoadAccessType.Unknown;
    public WetWeatherAccess WetWeatherAccess { get; set; } = WetWeatherAccess.Unknown;
    public bool? CanExitDuringRain { get; set; }
    public string? AccessNotes { get; set; }

    // Irrigation & Plumbing
    public bool HasIrrigation { get; set; }
    public IrrigationMethod IrrigationMethod { get; set; } = IrrigationMethod.None;
    public bool HasLimiters { get; set; }
    public LimiterType LimiterType { get; set; } = LimiterType.None;
    public decimal? LimiterFlowLph { get; set; }
    public int? LimitersPerTree { get; set; }

    public string? Notes { get; set; }

    public ICollection<FieldTreeGroup> TreeGroups { get; set; } = new List<FieldTreeGroup>();
    public ICollection<FieldStakeholder> Stakeholders { get; set; } = new List<FieldStakeholder>();
    public ICollection<SeasonFieldPlan> SeasonPlans { get; set; } = new List<SeasonFieldPlan>();
    public ICollection<HarvestLog> HarvestLogs { get; set; } = new List<HarvestLog>();
    public ICollection<MillBatchField> MillBatchAllocations { get; set; } = new List<MillBatchField>();
    public ICollection<FieldCareLog> CareLogs { get; set; } = new List<FieldCareLog>();
    public ICollection<WaterLog> WaterLogs { get; set; } = new List<WaterLog>();
    public ICollection<OilSale> DirectOilSales { get; set; } = new List<OilSale>();
}

public class FieldTreeGroup : BaseAuditableEntity
{
    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    public string Label { get; set; } = string.Empty;
    public int TreeCount { get; set; }
    public TreeAgeBracket AgeBracket { get; set; } = TreeAgeBracket.Unknown;
    public int? PlantingYear { get; set; }
    public string? Variety { get; set; }
    public OlivePurpose Purpose { get; set; } = OlivePurpose.Oil;
}

public class FieldStakeholder : BaseAuditableEntity
{
    public Guid FieldId { get; set; }
    public Field Field { get; set; } = null!;

    /// <summary>Nullable when the co-owner / absentee owner has not joined Ventema yet.</summary>
    public Guid? UserId { get; set; }
    public UserProfile? User { get; set; }

    public string? ExternalName { get; set; }
    public string? ExternalEmail { get; set; }
    public string? InvitationToken { get; set; }

    public FieldAccessRole AccessRole { get; set; } = FieldAccessRole.Viewer;
    public StakeholderRelationship RelationshipType { get; set; } = StakeholderRelationship.CoOwner;

    /// <summary>Share of net olive oil / revenue after mill retention (0–100%).</summary>
    public decimal NetOilSharePercent { get; set; }

    /// <summary>Share of field & harvest expenses borne by this party (0–100%, e.g. 0% if manager pays all).</summary>
    public decimal ExpenseSharePercent { get; set; }
}
