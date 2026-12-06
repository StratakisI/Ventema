namespace Ventema.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}

public record DailyForecastDto(
    DateOnly Date,
    decimal MinTempCelsius,
    decimal MaxTempCelsius,
    int PrecipitationProbabilityPercent,
    decimal PrecipitationMm,
    decimal MaxWindSpeedKmh);

public interface IWeatherForecastService
{
    Task<IReadOnlyList<DailyForecastDto>> GetSevenDayForecastAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default);
}
