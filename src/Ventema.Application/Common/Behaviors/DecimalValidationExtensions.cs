using FluentValidation;

namespace Ventema.Application.Common.Behaviors;

public static class DecimalValidationExtensions
{
    public static IRuleBuilderOptions<T, decimal> MaxDecimalPlaces<T>(
        this IRuleBuilder<T, decimal> ruleBuilder,
        int maxDecimals)
    {
        return ruleBuilder
            .Must(v => decimal.Round(v, maxDecimals) == v)
            .WithMessage($"Value cannot have more than {maxDecimals} decimal places.");
    }

    public static IRuleBuilderOptions<T, decimal?> MaxDecimalPlaces<T>(
        this IRuleBuilder<T, decimal?> ruleBuilder,
        int maxDecimals)
    {
        return ruleBuilder
            .Must(v => !v.HasValue || decimal.Round(v.Value, maxDecimals) == v.Value)
            .WithMessage($"Value cannot have more than {maxDecimals} decimal places.");
    }
}
