using Ventema.Application.Common.Interfaces;

namespace Ventema.Application.Features.Profile;

public static class ProfileMapper
{
    public static UserProfileDto ToDto(Ventema.Domain.Entities.UserProfile profile) =>
        new(
            profile.Id,
            profile.Email,
            profile.DisplayName,
            profile.PreferredLanguage,
            profile.TaxRegime,
            profile.DefaultVatRate,
            profile.GetSuggestedVatRate(),
            profile.DefaultSackWeightKg,
            profile.DefaultCrateWeightKg);
}
