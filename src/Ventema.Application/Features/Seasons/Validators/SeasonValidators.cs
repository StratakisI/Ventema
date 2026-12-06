using FluentValidation;

namespace Ventema.Application.Features.Seasons;

public class CreateHarvestSeasonCommandValidator : AbstractValidator<CreateHarvestSeasonCommand>
{
    public CreateHarvestSeasonCommandValidator()
    {
        RuleFor(x => x.StartYear).InclusiveBetween(1950, 2100);
        RuleFor(x => x.EndYear)
            .Must((cmd, end) => !end.HasValue || (end.Value >= cmd.StartYear && end.Value <= cmd.StartYear + 1))
            .WithMessage("EndYear must equal StartYear or StartYear + 1.");
        RuleFor(x => x.Name).MaximumLength(50);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public class UpdateSeasonStatusCommandValidator : AbstractValidator<UpdateSeasonStatusCommand>
{
    public UpdateSeasonStatusCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}

public class UpsertSeasonFieldPlanCommandValidator : AbstractValidator<UpsertSeasonFieldPlanCommand>
{
    public UpsertSeasonFieldPlanCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.EstimatedSacks).GreaterThan(0m).LessThanOrEqualTo(100000m)
            .When(x => x.EstimatedSacks.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public class ReorderSeasonFieldPlansCommandValidator : AbstractValidator<ReorderSeasonFieldPlansCommand>
{
    public ReorderSeasonFieldPlansCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.OrderedPlanIds).NotEmpty();
        RuleForEach(x => x.OrderedPlanIds).NotEmpty();
    }
}
