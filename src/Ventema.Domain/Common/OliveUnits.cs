namespace Ventema.Domain.Common;

/// <summary>
/// Domain unit conversion helpers for Greek olive grove and olive oil measurements.
/// Standard olive oil density at 20°C is ~0.916 kg/L, and a traditional Greek tin (τενεκές) holds 17 L (~15.6–16 kg).
/// </summary>
public static class OliveUnits
{
    public const decimal OilDensityKgPerLiter = 0.916m;
    public const decimal StandardTinLiters = 17.0m;
    public const decimal StandardTinWeightKg = 16.0m;
    public const decimal SquareMetersPerStremma = 1000.0m;

    public static decimal OilKgToLiters(decimal oilKg) =>
        Math.Round(oilKg / OilDensityKgPerLiter, 2, MidpointRounding.AwayFromZero);

    public static decimal OilLitersToKg(decimal liters) =>
        Math.Round(liters * OilDensityKgPerLiter, 2, MidpointRounding.AwayFromZero);

    public static decimal OilKgToTins(decimal oilKg, decimal tinWeightKg = StandardTinWeightKg) =>
        tinWeightKg <= 0 ? 0 : Math.Round(oilKg / tinWeightKg, 2, MidpointRounding.AwayFromZero);

    public static decimal SquareMetersToStremmata(decimal squareMeters) =>
        Math.Round(squareMeters / SquareMetersPerStremma, 3, MidpointRounding.AwayFromZero);
}
