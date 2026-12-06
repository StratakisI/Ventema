using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;

namespace Ventema.Infrastructure.Identity;

public class GoogleAuthVerifier(IOptions<GoogleAuthOptions> options) : IExternalAuthVerifier
{
    public async Task<ExternalUserPayload> VerifyGoogleIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var clientId = options.Value.ClientId;
        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new UnauthorizedAppException("Google authentication is not configured on the server.");
        }

        try
        {
            var validationSettings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = [clientId]
            };

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, validationSettings);

            if (string.IsNullOrWhiteSpace(payload.Email) || !payload.EmailVerified)
            {
                throw new UnauthorizedAppException("Google account does not have a verified email address.");
            }

            var displayName = !string.IsNullOrWhiteSpace(payload.Name)
                ? payload.Name
                : payload.Email.Split('@')[0];

            return new ExternalUserPayload(
                Provider: "Google",
                ProviderSubject: payload.Subject,
                Email: payload.Email,
                DisplayName: displayName,
                EmailVerified: payload.EmailVerified);
        }
        catch (InvalidJwtException)
        {
            throw new UnauthorizedAppException("Invalid or expired Google ID token.");
        }
    }
}
