using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Ventema.Application.Common.Exceptions;
using Ventema.Application.Common.Interfaces;
using Ventema.Application.Features.Auth;
using Ventema.Infrastructure.Identity;

namespace Ventema.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController(
    IMediator mediator,
    IOptions<JwtOptions> jwtOptionsAccessor,
    IHostEnvironment environment) : ControllerBase
{
    private readonly JwtOptions _jwtOptions = jwtOptionsAccessor.Value;

    public record RegisterRequest(string Email, string Password, string DisplayName, string PreferredLanguage = "el");
    public record LoginRequest(string Email, string Password);
    public record GoogleSignInRequest(string IdToken, string? PreferredLanguage = "el");

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var session = await mediator.Send(
            new RegisterCommand(request.Email, request.Password, request.DisplayName, request.PreferredLanguage),
            cancellationToken);

        SetRefreshCookie(session.RawRefreshToken, session.RefreshTokenExpiresAtUtc);
        return Ok(session.Response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var session = await mediator.Send(
            new LoginCommand(request.Email, request.Password),
            cancellationToken);

        SetRefreshCookie(session.RawRefreshToken, session.RefreshTokenExpiresAtUtc);
        return Ok(session.Response);
    }

    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> GoogleSignIn(
        [FromBody] GoogleSignInRequest request,
        CancellationToken cancellationToken)
    {
        var session = await mediator.Send(
            new GoogleSignInCommand(request.IdToken, request.PreferredLanguage),
            cancellationToken);

        SetRefreshCookie(session.RawRefreshToken, session.RefreshTokenExpiresAtUtc);
        return Ok(session.Response);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(_jwtOptions.RefreshCookieName, out var rawRefresh) ||
            string.IsNullOrWhiteSpace(rawRefresh))
        {
            throw new UnauthorizedAppException("Refresh token cookie is missing.");
        }

        var session = await mediator.Send(new RefreshTokenCommand(rawRefresh), cancellationToken);
        SetRefreshCookie(session.RawRefreshToken, session.RefreshTokenExpiresAtUtc);
        return Ok(session.Response);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(_jwtOptions.RefreshCookieName, out var rawRefresh);
        await mediator.Send(new LogoutCommand(rawRefresh), cancellationToken);

        Response.Cookies.Delete(_jwtOptions.RefreshCookieName, BuildCookieOptions(DateTimeOffset.UtcNow.AddDays(-1)));
        return NoContent();
    }

    private void SetRefreshCookie(string rawRefreshToken, DateTimeOffset expiresAtUtc)
    {
        Response.Cookies.Append(_jwtOptions.RefreshCookieName, rawRefreshToken, BuildCookieOptions(expiresAtUtc));
    }

    private CookieOptions BuildCookieOptions(DateTimeOffset expiresAtUtc) =>
        new()
        {
            HttpOnly = true,
            Secure = !environment.IsDevelopment(),
            SameSite = SameSiteMode.Lax,
            Path = "/api",
            Expires = expiresAtUtc
        };
}
