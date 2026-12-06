using FluentValidation;
using Ventema.Application.Common.Behaviors;
using Ventema.Domain.Enums;

namespace Ventema.Application.Features.Mill;

public class UpsertMillBatchPayloadValidator : AbstractValidator<UpsertMillBatchPayload>
{
    public UpsertMillBatchPayloadValidator()
    {
        RuleFor(x => x.MillName).MaximumLength(200);
        RuleFor(x => x.OlivesWeightKg).GreaterThan(0m).LessThanOrEqualTo(5000000m).MaxDecimalPlaces(2);
        RuleFor(x => x.OilProducedKg).GreaterThan(0m).MaxDecimalPlaces(2)
            .Must((p, oil) => oil <= p.OlivesWeightKg)
            .WithMessage("Produced oil weight cannot exceed input olives weight.");

        RuleFor(x => x.MillRetainedOilKg).GreaterThanOrEqualTo(0m).MaxDecimalPlaces(2);
        RuleFor(x => x.MillRetainedPercent).InclusiveBetween(0m, 100m).MaxDecimalPlaces(2)
            .When(x => x.MillRetainedPercent.HasValue);
        RuleFor(x => x.MillCashFeeNet).GreaterThanOrEqualTo(0m).MaxDecimalPlaces(2);
        RuleFor(x => x.MillCashVatAmount).GreaterThanOrEqualTo(0m).MaxDecimalPlaces(2);
        RuleFor(x => x.AcidityPercent).InclusiveBetween(0m, 20m).MaxDecimalPlaces(2)
            .When(x => x.AcidityPercent.HasValue);
        RuleFor(x => x.ExtractionTempCelsius).InclusiveBetween(0m, 100m)
            .When(x => x.ExtractionTempCelsius.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1500);

        RuleForEach(x => x.FieldAllocations).ChildRules(alloc =>
        {
            alloc.RuleFor(a => a.FieldId).NotEmpty();
            alloc.RuleFor(a => a.CustomSharePercent)
                .GreaterThan(0m).LessThanOrEqualTo(100m)
                .When(a => a.CustomSharePercent.HasValue);
        });

        RuleFor(x => x)
            .Must(ValidateAllocationShape)
            .WithMessage("FieldAllocations must match AllocationMode (1 field for SingleField, 2+ distinct fields for ProportionalMultiField, or empty for SeasonUnallocated).");
    }

    private static bool ValidateAllocationShape(UpsertMillBatchPayload payload)
    {
        var list = payload.FieldAllocations ?? [];
        var distinctCount = list.Select(f => f.FieldId).Where(id => id != Guid.Empty).Distinct().Count();

        return payload.AllocationMode switch
        {
            MillAllocationMode.SingleField => distinctCount == 1 && list.Count == 1,
            MillAllocationMode.ProportionalMultiField => distinctCount >= 2 && distinctCount == list.Count,
            MillAllocationMode.SeasonUnallocated => list.Count == 0,
            _ => false
        };
    }
}

public class CreateMillBatchCommandValidator : AbstractValidator<CreateMillBatchCommand>
{
    public CreateMillBatchCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertMillBatchPayloadValidator());
    }
}

public class UpdateMillBatchCommandValidator : AbstractValidator<UpdateMillBatchCommand>
{
    public UpdateMillBatchCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.BatchId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertMillBatchPayloadValidator());
    }
}

public class UpsertSeasonMillPayloadValidator : AbstractValidator<UpsertSeasonMillPayload>
{
    public UpsertSeasonMillPayloadValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Location).MaximumLength(200);
        RuleFor(x => x.DefaultPaymentMethod).IsInEnum();
        RuleFor(x => x.DefaultRetainedPercent).InclusiveBetween(0m, 100m).MaxDecimalPlaces(2)
            .When(x => x.DefaultRetainedPercent.HasValue);
        RuleFor(x => x.DefaultCashRatePerKgOlives).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(50m).MaxDecimalPlaces(4)
            .When(x => x.DefaultCashRatePerKgOlives.HasValue);
        RuleFor(x => x.DefaultCashVatRate).InclusiveBetween(0m, 100m).MaxDecimalPlaces(2);
        RuleFor(x => x.DefaultExtractionTempClass).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

public class CreateSeasonMillCommandValidator : AbstractValidator<CreateSeasonMillCommand>
{
    public CreateSeasonMillCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertSeasonMillPayloadValidator());
    }
}

public class UpdateSeasonMillCommandValidator : AbstractValidator<UpdateSeasonMillCommand>
{
    public UpdateSeasonMillCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.MillId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertSeasonMillPayloadValidator());
    }
}
