using FluentValidation;

namespace Ventema.Application.Features.Profile;

public class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.PreferredLanguage).Must(lang => lang is "el" or "en")
            .WithMessage("PreferredLanguage must be 'el' or 'en'.");
        RuleFor(x => x.TaxRegime).IsInEnum();
        RuleFor(x => x.DefaultVatRate).InclusiveBetween(0m, 100m);
        RuleFor(x => x.DefaultSackWeightKg).GreaterThan(0m).LessThanOrEqualTo(200m);
        RuleFor(x => x.DefaultCrateWeightKg).GreaterThan(0m).LessThanOrEqualTo(1000m);
    }
}
