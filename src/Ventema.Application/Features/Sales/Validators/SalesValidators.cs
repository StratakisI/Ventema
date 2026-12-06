using FluentValidation;
using Ventema.Application.Common.Behaviors;

namespace Ventema.Application.Features.Sales;

public class UpsertOilSalePayloadValidator : AbstractValidator<UpsertOilSalePayload>
{
    public UpsertOilSalePayloadValidator()
    {
        RuleFor(x => x.QuantityOilKg).GreaterThan(0m).LessThanOrEqualTo(5000000m).MaxDecimalPlaces(2);
        RuleFor(x => x.PricePerKgNet).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(500m).MaxDecimalPlaces(3);
        RuleFor(x => x.BuyerType).IsInEnum();
        RuleFor(x => x.BuyerName).MaximumLength(200);
        RuleFor(x => x.VatRate).InclusiveBetween(0m, 100m).MaxDecimalPlaces(2)
            .When(x => x.VatRate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(1500);
    }
}

public class CreateOilSaleCommandValidator : AbstractValidator<CreateOilSaleCommand>
{
    public CreateOilSaleCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertOilSalePayloadValidator());
    }
}

public class UpdateOilSaleCommandValidator : AbstractValidator<UpdateOilSaleCommand>
{
    public UpdateOilSaleCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.SaleId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new UpsertOilSalePayloadValidator());
    }
}

public class CreateOilDistributionPayloadValidator : AbstractValidator<CreateOilDistributionPayload>
{
    public CreateOilDistributionPayloadValidator()
    {
        RuleFor(x => x.FieldId).NotEmpty();
        RuleFor(x => x.DistributionType).IsInEnum();
        RuleFor(x => x.QuantityOilKg).GreaterThan(0m).LessThanOrEqualTo(5000000m).MaxDecimalPlaces(2);
        RuleFor(x => x.RecipientName).MaximumLength(200);
        RuleFor(x => x.Notes).MaximumLength(1500);
    }
}

public class CreateOilDistributionCommandValidator : AbstractValidator<CreateOilDistributionCommand>
{
    public CreateOilDistributionCommandValidator()
    {
        RuleFor(x => x.SeasonId).NotEmpty();
        RuleFor(x => x.Data).NotNull().SetValidator(new CreateOilDistributionPayloadValidator());
    }
}
