namespace Ventema.Domain.Enums;

public enum ProducerTaxRegime
{
    /// <summary>Ιδιώτης / Μη επαγγελματίας (0% default VAT)</summary>
    Private = 0,

    /// <summary>Ειδικό Καθεστώς Αγροτών (flat-rate VAT refund regime, typically 6%)</summary>
    SpecialRegime = 1,

    /// <summary>Κανονικό Καθεστώς Αγροτών (standard VAT regime, typically 13% on olive oil)</summary>
    StandardRegime = 2
}

public enum TreeAgeBracket
{
    Unknown = 0,
    YoungUnder10 = 1,
    Productive10To50 = 2,
    Mature50To100 = 3,
    AncientOver100 = 4
}

public enum OlivePurpose
{
    Oil = 0,
    Table = 1,
    Dual = 2
}

public enum TerrainType
{
    Unknown = 0,
    Flat = 1,
    GentleSlope = 2,
    SteepHill = 3,
    Terraced = 4
}

public enum SoilType
{
    Unknown = 0,
    Clay = 1,
    Sandy = 2,
    Loamy = 3,
    Calcareous = 4,
    Rocky = 5,
    Other = 99
}

public enum RoadAccessType
{
    Unknown = 0,
    PavedRoad = 1,
    PassableRuralRoad = 2,
    Rough4x4Only = 3,
    FootpathOnly = 4
}

public enum WetWeatherAccess
{
    Unknown = 0,
    AllWeather = 1,
    NeedsDryingAfterRain = 2,
    InaccessibleWhenWet = 3
}

public enum IrrigationMethod
{
    None = 0,
    Drip = 1,
    MicroSprinkler = 2,
    Hose = 3,
    Other = 99
}

public enum LimiterType
{
    None = 0,
    PressureCompensating = 1,
    StandardInline = 2,
    Adjustable = 3,
    Other = 99
}

public enum FieldOwnershipType
{
    /// <summary>Ιδιόκτητο χωράφι</summary>
    Owned = 0,

    /// <summary>Ενοικιαζόμενο με χρήματα (€ / έτος)</summary>
    RentedCash = 1,

    /// <summary>Ενοικιαζόμενο με λάδι ανά δέντρο (kg λαδιού / δέντρο)</summary>
    RentedOilPerTree = 2,

    /// <summary>Μισακά / Σεμπριά</summary>
    Misaka = 3
}

public enum FieldAccessRole
{
    Viewer = 0,
    Editor = 1,
    Owner = 2
}

public enum StakeholderRelationship
{
    Owner = 0,
    Manager = 1,
    CoOwner = 2,
    FamilyHelper = 3
}

public enum SeasonStatus
{
    Active = 0,
    Closed = 1
}

public enum FieldPlanStatus
{
    Planned = 0,
    InProgress = 1,
    Paused = 2,
    Completed = 3
}

public enum HarvestContainerType
{
    Sack = 0,
    CrateBasket = 1,
    Trailer = 2
}

public enum MillPaymentMethod
{
    OilRetention = 0,
    Cash = 1,
    Mixed = 2
}

public enum OilQualityGrade
{
    Unknown = 0,
    ExtraVirgin = 1,
    Virgin = 2,
    Lampante = 3
}

public enum ExtractionTemperatureClass
{
    Unknown = 0,
    ColdExtraction = 1,
    Standard = 2
}

public enum MillAllocationMode
{
    SingleField = 0,
    ProportionalMultiField = 1,
    SeasonUnallocated = 2
}

public enum OilBuyerType
{
    Private = 0,
    Wholesale = 1,
    Cooperative = 2,
    RetailTin = 3
}

public enum CareCategory
{
    Fertilizer = 0,
    PestSpray = 1,
    MechanicalTillage = 2,
    WeedSpray = 3,
    Pruning = 4,
    OtherExpense = 99
}

public enum TillageSubType
{
    None = 0,
    /// <summary>Όργωμα</summary>
    Orgoma = 1,
    /// <summary>Καλλιεργητής</summary>
    Kaliergitis = 2,
    /// <summary>Φρέζα</summary>
    Freza = 3,
    /// <summary>Αλέτρι</summary>
    Aletri = 4,
    Other = 99
}

public enum WaterSourceType
{
    Irrigation = 0,
    Rainfall = 1
}

public enum OilDistributionType
{
    OilRent = 0,
    MisakaShare = 1
}
