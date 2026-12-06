using Ventema.Domain.Enums;

namespace Ventema.Application.Common.Interfaces;

public record ExternalUserPayload(
    string Provider,
    string ProviderSubject,
    string Email,
    string DisplayName,
    bool EmailVerified);

public interface IExternalAuthVerifier
{
    Task<ExternalUserPayload> VerifyGoogleIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}

public record UserProfileDto(
    Guid Id,
    string Email,
    string DisplayName,
    string PreferredLanguage,
    ProducerTaxRegime TaxRegime,
    decimal DefaultVatRate,
    decimal SuggestedVatRate,
    decimal DefaultSackWeightKg,
    decimal DefaultCrateWeightKg);

public record AuthResponseDto(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    UserProfileDto User);

public record AuthSessionResult(
    AuthResponseDto Response,
    string RawRefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc);

public interface IAuthService
{
    Task<AuthSessionResult> RegisterAsync(
        string email,
        string password,
        string displayName,
        string preferredLanguage,
        CancellationToken cancellationToken = default);

    Task<AuthSessionResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthSessionResult> LoginWithGoogleAsync(
        string idToken,
        string? preferredLanguage,
        CancellationToken cancellationToken = default);

    Task<AuthSessionResult> RefreshAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken = default);

    Task RevokeRefreshTokenAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken = default);
}
