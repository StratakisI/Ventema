using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Profile;
using Ventema.Domain.Entities;

namespace Ventema.Infrastructure.Identity;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    AppIdentityDbContext identityDbContext,
    IApplicationDbContext appDbContext,
    IExternalAuthVerifier externalAuthVerifier,
    IOptions<JwtOptions> jwtOptionsAccessor) : IAuthService
{
    private readonly JwtOptions _jwtOptions = jwtOptionsAccessor.Value;

    public async Task<AuthSessionResult> RegisterAsync(
        string email,
        string password,
        string displayName,
        string preferredLanguage,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var existing = await userManager.FindByEmailAsync(normalizedEmail);
        if (existing is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var user = new ApplicationUser
        {
            Id = Guid.CreateVersion7(),
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = displayName,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            throw new FluentValidation.ValidationException(message);
        }

        var profile = await EnsureUserProfileAsync(user.Id, normalizedEmail, displayName, preferredLanguage, cancellationToken);
        return await CreateSessionAsync(user, profile, cancellationToken);
    }

    public async Task<AuthSessionResult> LoginAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var user = await userManager.FindByEmailAsync(normalizedEmail);

        if (user is null || !await userManager.CheckPasswordAsync(user, password))
        {
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        var profile = await EnsureUserProfileAsync(user.Id, normalizedEmail, user.DisplayName, "el", cancellationToken);
        return await CreateSessionAsync(user, profile, cancellationToken);
    }

    public async Task<AuthSessionResult> LoginWithGoogleAsync(
        string idToken,
        string? preferredLanguage,
        CancellationToken cancellationToken = default)
    {
        var externalUser = await externalAuthVerifier.VerifyGoogleIdTokenAsync(idToken, cancellationToken);
        var normalizedEmail = externalUser.Email.Trim().ToLowerInvariant();

        var user = await userManager.FindByLoginAsync(externalUser.Provider, externalUser.ProviderSubject);
        if (user is null)
        {
            user = await userManager.FindByEmailAsync(normalizedEmail);
            if (user is null)
            {
                user = new ApplicationUser
                {
                    Id = Guid.CreateVersion7(),
                    UserName = normalizedEmail,
                    Email = normalizedEmail,
                    DisplayName = externalUser.DisplayName,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user);
                if (!createResult.Succeeded)
                {
                    var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
                    throw new UnauthorizedAppException(message);
                }
            }

            var loginInfo = new UserLoginInfo(externalUser.Provider, externalUser.ProviderSubject, externalUser.Provider);
            await userManager.AddLoginAsync(user, loginInfo);
        }

        var profile = await EnsureUserProfileAsync(
            user.Id,
            normalizedEmail,
            externalUser.DisplayName,
            preferredLanguage ?? "el",
            cancellationToken);

        return await CreateSessionAsync(user, profile, cancellationToken);
    }

    public async Task<AuthSessionResult> RefreshAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashRefreshToken(rawRefreshToken);

        var storedToken = await identityDbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null || !storedToken.IsActive)
        {
            throw new UnauthorizedAppException("Refresh token is invalid or expired.");
        }

        var user = storedToken.User;
        var profile = await EnsureUserProfileAsync(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            "el",
            cancellationToken);

        var (newRawRefresh, newEntity) = BuildRefreshToken(user.Id);

        storedToken.RevokedAtUtc = DateTimeOffset.UtcNow;
        storedToken.ReplacedByTokenHash = newEntity.TokenHash;
        identityDbContext.RefreshTokens.Add(newEntity);
        await identityDbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, accessExpiresAt) = CreateJwtAccessToken(user, profile);

        return new AuthSessionResult(
            new AuthResponseDto(accessToken, accessExpiresAt, ProfileMapper.ToDto(profile)),
            newRawRefresh,
            newEntity.ExpiresAtUtc);
    }

    public async Task RevokeRefreshTokenAsync(
        string rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        var tokenHash = HashRefreshToken(rawRefreshToken);
        var storedToken = await identityDbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is not null && storedToken.IsActive)
        {
            storedToken.RevokedAtUtc = DateTimeOffset.UtcNow;
            await identityDbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<UserProfile> EnsureUserProfileAsync(
        Guid userId,
        string email,
        string displayName,
        string preferredLanguage,
        CancellationToken cancellationToken)
    {
        var profile = await appDbContext.UserProfiles
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

        if (profile is null)
        {
            // Check by email in case external IdP migration happens later
            profile = await appDbContext.UserProfiles
                .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
        }

        if (profile is null)
        {
            profile = new UserProfile
            {
                Id = userId,
                Email = email,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? email.Split('@')[0] : displayName,
                PreferredLanguage = preferredLanguage is "en" ? "en" : "el"
            };
            appDbContext.UserProfiles.Add(profile);
            await appDbContext.SaveChangesAsync(cancellationToken);
        }

        // Auto-link any pending field invitations matching this verified email
        if (!string.IsNullOrWhiteSpace(email))
        {
            var pendingShares = await appDbContext.FieldStakeholders
                .Where(s => s.UserId == null && s.ExternalEmail != null && s.ExternalEmail.ToLower() == email)
                .ToListAsync(cancellationToken);

            if (pendingShares.Count > 0)
            {
                foreach (var share in pendingShares)
                {
                    share.UserId = profile.Id;
                    share.InvitationToken = null;
                }

                await appDbContext.SaveChangesAsync(cancellationToken);
            }
        }

        return profile;
    }

    private async Task<AuthSessionResult> CreateSessionAsync(
        ApplicationUser user,
        UserProfile profile,
        CancellationToken cancellationToken)
    {
        var (rawRefresh, refreshEntity) = BuildRefreshToken(user.Id);
        identityDbContext.RefreshTokens.Add(refreshEntity);
        await identityDbContext.SaveChangesAsync(cancellationToken);

        var (accessToken, accessExpiresAt) = CreateJwtAccessToken(user, profile);

        return new AuthSessionResult(
            new AuthResponseDto(accessToken, accessExpiresAt, ProfileMapper.ToDto(profile)),
            rawRefresh,
            refreshEntity.ExpiresAtUtc);
    }

    private (string AccessToken, DateTimeOffset ExpiresAtUtc) CreateJwtAccessToken(
        ApplicationUser user,
        UserProfile profile)
    {
        if (string.IsNullOrWhiteSpace(_jwtOptions.SigningKey) || _jwtOptions.SigningKey.Length < 32)
        {
            throw new InvalidOperationException("Authentication:Jwt:SigningKey must be at least 32 characters.");
        }

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(_jwtOptions.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, profile.Id.ToString()),
            new(ClaimTypes.NameIdentifier, profile.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, profile.Email),
            new(ClaimTypes.Email, profile.Email),
            new("name", profile.DisplayName),
            new("lang", profile.PreferredLanguage),
            new(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwtOptions.Issuer,
            audience: _jwtOptions.Audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    private (string RawToken, RefreshToken Entity) BuildRefreshToken(Guid userId)
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        var rawToken = Base64UrlEncoder.Encode(bytes);

        var entity = new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            TokenHash = HashRefreshToken(rawToken),
            CreatedAtUtc = DateTimeOffset.UtcNow,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddDays(_jwtOptions.RefreshTokenDays)
        };

        return (rawToken, entity);
    }

    private static string HashRefreshToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexStringLower(hashBytes);
    }
}
