namespace Ventema.Infrastructure.Identity;

public class JwtOptions
{
    public const string SectionName = "Authentication:Jwt";

    public string Issuer { get; set; } = "Ventema.Api";
    public string Audience { get; set; } = "Ventema.Web";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
    public string RefreshCookieName { get; set; } = "ventema_rt";
}

public class GoogleAuthOptions
{
    public const string SectionName = "Authentication:Google";

    public string ClientId { get; set; } = string.Empty;
}

public class WeatherOptions
{
    public const string SectionName = "Weather";

    public string BaseUrl { get; set; } = "https://api.open-meteo.com";
    public int CacheMinutes { get; set; } = 30;
}
