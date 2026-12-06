using FluentValidation;
using Ventema.Application.Common.Geo;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Fields;

public class UpsertFieldPayloadValidator : AbstractValidator<UpsertFieldPayload>
{
    public UpsertFieldPayloadValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.OwnershipType).IsInEnum();
        RuleFor(x => x.AnnualRentCash)
            .NotNull().WithMessage("Annual rent is required for cash-rented fields.")
            .GreaterThan(0m).LessThanOrEqualTo(1000000m)
            .Must(v => v.HasValue && v.Value == decimal.Truncate(v.Value))
            .WithMessage("Annual rent must be a whole number (no decimals).")
            .When(x => x.OwnershipType == FieldOwnershipType.RentedCash);
        RuleFor(x => x.RentOilKgPerTree)
            .NotNull().WithMessage("Oil rent per tree is required for oil-rented fields.")
            .GreaterThan(0m).LessThanOrEqualTo(100m)
            .Must(v => v.HasValue && v.Value == decimal.Truncate(v.Value))
            .WithMessage("Oil rent per tree must be a whole number (no decimals).")
            .When(x => x.OwnershipType == FieldOwnershipType.RentedOilPerTree);
        RuleFor(x => x.LandlordName).MaximumLength(150);
        RuleFor(x => x.AreaStremmata).GreaterThan(0m).LessThanOrEqualTo(50000m)
            .When(x => x.AreaStremmata.HasValue);

        RuleFor(x => x.PinLatitude).InclusiveBetween(-90d, 90d)
            .When(x => x.PinLatitude.HasValue);
        RuleFor(x => x.PinLongitude).InclusiveBetween(-180d, 180d)
            .When(x => x.PinLongitude.HasValue);
        RuleFor(x => x)
            .Must(x => x.PinLatitude.HasValue == x.PinLongitude.HasValue)
            .WithMessage("Both latitude and longitude must be provided together.");

        RuleFor(x => x.BoundaryGeoJson)
            .Must(geo => GeoJsonHelper.TryValidateAndGetCentroid(geo, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.BoundaryGeoJson))
            .WithMessage("BoundaryGeoJson must be a valid GeoJSON Polygon.");

        RuleFor(x => x.TotalTreeCount).GreaterThanOrEqualTo(0).LessThanOrEqualTo(500000)
            .When(x => x.TotalTreeCount.HasValue);
        RuleFor(x => x.ApproximateAgeYears).InclusiveBetween(0, 3000)
            .When(x => x.ApproximateAgeYears.HasValue);
        RuleFor(x => x.PrimaryVariety).MaximumLength(100);
        RuleFor(x => x.SoilNotes).MaximumLength(500);
        RuleFor(x => x.AccessNotes).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.LimiterFlowLph).GreaterThan(0m).LessThanOrEqualTo(1000m)
            .When(x => x.LimiterFlowLph.HasValue);
        RuleFor(x => x.LimitersPerTree).InclusiveBetween(1, 50)
            .When(x => x.LimitersPerTree.HasValue);

        RuleForEach(x => x.TreeGroups).ChildRules(group =>
        {
            group.RuleFor(g => g.Label).NotEmpty().MaximumLength(150);
            group.RuleFor(g => g.TreeCount).GreaterThan(0).LessThanOrEqualTo(500000);
            group.RuleFor(g => g.Variety).MaximumLength(100);
            group.RuleFor(g => g.PlantingYear).InclusiveBetween(1500, 2100)
                .When(g => g.PlantingYear.HasValue);
        });
    }
}

public class CreateFieldCommandValidator : AbstractValidator<CreateFieldCommand>
{
    public CreateFieldCommandValidator()
    {
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertFieldPayloadValidator());
    }
}

public class UpdateFieldCommandValidator : AbstractValidator<UpdateFieldCommand>
{
    public UpdateFieldCommandValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertFieldPayloadValidator());
    }
}

public class AddFieldStakeholderCommandValidator : AbstractValidator<AddFieldStakeholderCommand>
{
    public AddFieldStakeholderCommandValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.ExternalName) || !string.IsNullOrWhiteSpace(x.Email))
            .WithMessage("Either a name or an email address is required for a stakeholder.");
        RuleFor(x => x.ExternalName).MaximumLength(150);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256)
            .When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.AccessRole).IsInEnum();
        RuleFor(x => x.RelationshipType).IsInEnum();
        RuleFor(x => x.NetOilSharePercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.ExpenseSharePercent).InclusiveBetween(0m, 100m);
    }
}

public class UpdateFieldStakeholderCommandValidator : AbstractValidator<UpdateFieldStakeholderCommand>
{
    public UpdateFieldStakeholderCommandValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.StakeholderId).NotEmpty();
        RuleFor(x => x.ExternalName).MaximumLength(150);
        RuleFor(x => x.AccessRole).IsInEnum();
        RuleFor(x => x.RelationshipType).IsInEnum();
        RuleFor(x => x.NetOilSharePercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.ExpenseSharePercent).InclusiveBetween(0m, 100m);
    }
}

public class AcceptFieldInvitationCommandValidator : AbstractValidator<AcceptFieldInvitationCommand>
{
    public AcceptFieldInvitationCommandValidator()
    {
        RuleFor(x => x.InvitationToken).NotEmpty().MaximumLength(128);
    }
}
