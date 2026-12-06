using FluentValidation;

namespace Ventema.Application.Features.Care;

public class UpsertFieldCareLogPayloadValidator : AbstractValidator<UpsertFieldCareLogPayload>
{
    public UpsertFieldCareLogPayloadValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.TillageSubType).IsInEnum();
        RuleFor(x => x.ProductName).MaximumLength(200);
        RuleFor(x => x.TargetPestOrPurpose).MaximumLength(200);
        RuleFor(x => x.QuantityApplied).GreaterThan(0m).LessThanOrEqualTo(1000000m)
            .When(x => x.QuantityApplied.HasValue);
        RuleFor(x => x.QuantityUnit).MaximumLength(40);
        RuleFor(x => x.LaborDays).GreaterThan(0m).LessThanOrEqualTo(1000m)
            .When(x => x.LaborDays.HasValue);
        RuleFor(x => x.NetCost).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(1000000m);
        RuleFor(x => x.VatRate).InclusiveBetween(0m, 100m);
        RuleFor(x => x.Notes).MaximumLength(1500);
    }
}

public class CreateFieldCareLogCommandValidator : AbstractValidator<CreateFieldCareLogCommand>
{
    public CreateFieldCareLogCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertFieldCareLogPayloadValidator());
    }
}

public class UpdateFieldCareLogCommandValidator : AbstractValidator<UpdateFieldCareLogCommand>
{
    public UpdateFieldCareLogCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.CareLogId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertFieldCareLogPayloadValidator());
    }
}
