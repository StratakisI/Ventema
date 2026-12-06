using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Ventema.Application.Common.Interfaces;
using Ventema.Infrastructure.Identity;

namespace Ventema.Infrastructure.Services;

public class OpenMeteoWeatherService(
    HttpClient httpClient,
    IMemoryCache memoryCache,
    IOptions<WeatherOptions> weatherOptions) : IWeatherForecastService
{
    private readonly WeatherOptions _options = weatherOptions.Value;

    public async Task<IReadOnlyList<DailyForecastDto>> GetSevenDayForecastAsync(
        double latitude,
        double longitude,
        CancellationToken cancellationToken = default)
    {
        var latRounded = Math.Round(latitude, 3).ToString(CultureInfo.InvariantCulture);
        var lngRounded = Math.Round(longitude, 3).ToString(CultureInfo.InvariantCulture);
        var cacheKey = $"wx:{latRounded}:{lngRounded}";

        if (memoryCache.TryGetValue<IReadOnlyList<DailyForecastDto>>(cacheKey, out var cached) && cached is not null)
        {
            return cached;
        }

        var path = $"/v1/forecast?latitude={latRounded}&longitude={lngRounded}" +
                   "&daily=temperature_2m_min,temperature_2m_max,precipitation_probability_max,precipitation_sum,wind_speed_10m_max" +
                   "&timezone=auto&forecast_days=7";

        var payload = await httpClient.GetFromJsonAsync<OpenMeteoResponse>(path, cancellationToken);
        if (payload?.Daily?.Time is null)
        {
            return [];
        }

        var list = new List<DailyForecastDto>(payload.Daily.Time.Count);
        for (var i = 0; i < payload.Daily.Time.Count; i++)
        {
            if (!DateOnly.TryParse(payload.Daily.Time[i], CultureInfo.InvariantCulture, out var date))
            {
                continue;
            }

            list.Add(new DailyForecastDto(
                Date: date,
                MinTempCelsius: GetAtOrDefault(payload.Daily.MinTemps, i),
                MaxTempCelsius: GetAtOrDefault(payload.Daily.MaxTemps, i),
                PrecipitationProbabilityPercent: (int)GetAtOrDefault(payload.Daily.PrecipitationProbability, i),
                PrecipitationMm: GetAtOrDefault(payload.Daily.PrecipitationSum, i),
                MaxWindSpeedKmh: GetAtOrDefault(payload.Daily.WindSpeedMax, i)));
        }

        memoryCache.Set(cacheKey, (IReadOnlyList<DailyForecastDto>)list, TimeSpan.FromMinutes(_options.CacheMinutes));
        return list;
    }

    private static decimal GetAtOrDefault(IReadOnlyList<decimal>? values, int index) =>
        values is not null && index < values.Count ? values[index] : 0m;

    private sealed class OpenMeteoResponse
    {
        [JsonPropertyName("daily")]
        public OpenMeteoDaily? Daily { get; set; }
    }

    private sealed class OpenMeteoDaily
    {
        [JsonPropertyName("time")]
        public List<string> Time { get; set; } = [];

        [JsonPropertyName("temperature_2m_min")]
        public List<decimal>? MinTemps { get; set; }

        [JsonPropertyName("temperature_2m_max")]
        public List<decimal>? MaxTemps { get; set; }

        [JsonPropertyName("precipitation_probability_max")]
        public List<decimal>? PrecipitationProbability { get; set; }

        [JsonPropertyName("precipitation_sum")]
        public List<decimal>? PrecipitationSum { get; set; }

        [JsonPropertyName("wind_speed_10m_max")]
        public List<decimal>? WindSpeedMax { get; set; }
    }
}
