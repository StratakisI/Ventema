using FluentValidation;
using Ventema.Application.Common.Behaviors;

namespace Ventema.Application.Features.Water;

public class UpsertWaterLogPayloadValidator : AbstractValidator<UpsertWaterLogPayload>
{
    public UpsertWaterLogPayloadValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.SourceType).IsInEnum();
        RuleFor(x => x.DurationHours).GreaterThan(0m).LessThanOrEqualTo(720m).MaxDecimalPlaces(2)
            .When(x => x.DurationHours.HasValue);
        RuleFor(x => x.WaterVolumeCubicMeters).GreaterThan(0m).LessThanOrEqualTo(1000000m).MaxDecimalPlaces(2)
            .When(x => x.WaterVolumeCubicMeters.HasValue);
        RuleFor(x => x.RainfallMm).GreaterThan(0m).LessThanOrEqualTo(2000m).MaxDecimalPlaces(2)
            .When(x => x.RainfallMm.HasValue);
        RuleFor(x => x.Cost).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(100000m).MaxDecimalPlaces(2)
            .When(x => x.Cost.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public class CreateWaterLogCommandValidator : AbstractValidator<CreateWaterLogCommand>
{
    public CreateWaterLogCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertWaterLogPayloadValidator());
    }
}

public class UpdateWaterLogCommandValidator : AbstractValidator<UpdateWaterLogCommand>
{
    public UpdateWaterLogCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.WaterLogId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertWaterLogPayloadValidator());
    }
}
