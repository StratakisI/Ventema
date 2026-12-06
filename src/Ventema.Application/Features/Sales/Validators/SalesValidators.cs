using FluentValidation;

namespace Ventema.Application.Features.Sales;

public class UpsertOilSalePayloadValidator : AbstractValidator<UpsertOilSalePayload>
{
    public UpsertOilSalePayloadValidator()
    {
        RuleFor(x => x.QuantityOilKg).GreaterThan(0m).LessThanOrEqualTo(5000000m);
        RuleFor(x => x.PricePerKgNet).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(500m);
        RuleFor(x => x.BuyerType).IsInEnum();
        RuleFor(x => x.BuyerName).MaximumLength(200);
        RuleFor(x => x.VatRate).InclusiveBetween(0m, 100m)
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
