using Ventema.Domain.Common;
using Ventema.Domain.Enums;

namespace Ventema.Domain.Entities;

public class UserProfile : BaseAuditableEntity
{
    public string Email { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PreferredLanguage { get; set; } = "el";
    public ProducerTaxRegime TaxRegime { get; set; } = ProducerTaxRegime.Private;
    public decimal DefaultVatRate { get; set; } = 0m;
    public decimal DefaultSackWeightKg { get; set; } = 45m;
    /// <summary>Large basket (κοφίνι) typically holds about 7 sacks (~315 kg).</summary>
    public decimal DefaultCrateWeightKg { get; set; } = 315m;

    public ICollection<Field> OwnedFields { get; set; } = new List<Field>();
    public ICollection<FieldStakeholder> FieldCollaborations { get; set; } = new List<FieldStakeholder>();
    public ICollection<HarvestSeason> Seasons { get; set; } = new List<HarvestSeason>();

    public decimal GetSuggestedVatRate() => TaxRegime switch
    {
        ProducerTaxRegime.StandardRegime => DefaultVatRate > 0 ? DefaultVatRate : 13m,
        ProducerTaxRegime.SpecialRegime => DefaultVatRate > 0 ? DefaultVatRate : 6m,
        _ => DefaultVatRate
    };
}
