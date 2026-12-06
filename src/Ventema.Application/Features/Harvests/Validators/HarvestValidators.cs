using FluentValidation;
using Ventema.Application.Common.Behaviors;

namespace Ventema.Application.Features.Harvests;

public class UpsertHarvestLogPayloadValidator : AbstractValidator<UpsertHarvestLogPayload>
{
    public UpsertHarvestLogPayloadValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.ContainerType).IsInEnum();
        RuleFor(x => x.ContainerCount).GreaterThan(0m).LessThanOrEqualTo(100000m).MaxDecimalPlaces(2);
        RuleFor(x => x.UnitWeightKg).GreaterThan(0m).LessThanOrEqualTo(50000m).MaxDecimalPlaces(2)
            .When(x => x.UnitWeightKg.HasValue);
        RuleFor(x => x.EstimatedTotalKg).GreaterThan(0m).LessThanOrEqualTo(5000000m).MaxDecimalPlaces(2)
            .When(x => x.EstimatedTotalKg.HasValue);
        RuleFor(x => x.CrewName).MaximumLength(120);
        RuleFor(x => x.DaysCount).InclusiveBetween(1, 180);
        RuleFor(x => x.WorkersCount).InclusiveBetween(1, 500)
            .When(x => x.WorkersCount.HasValue);
        RuleFor(x => x.PaidWorkerDays).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(2000m)
            .When(x => x.PaidWorkerDays.HasValue);
        RuleFor(x => x.LaborTotalCost).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(1000000m).MaxDecimalPlaces(2)
            .When(x => x.LaborTotalCost.HasValue);
        RuleFor(x => x.UnpaidFamilyWorkerDays).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(2000m)
            .When(x => x.UnpaidFamilyWorkerDays.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1500);
    }
}

public class CreateHarvestLogCommandValidator : AbstractValidator<CreateHarvestLogCommand>
{
    public CreateHarvestLogCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertHarvestLogPayloadValidator());
    }
}

public class UpdateHarvestLogCommandValidator : AbstractValidator<UpdateHarvestLogCommand>
{
    public UpdateHarvestLogCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.LogId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertHarvestLogPayloadValidator());
    }
}
