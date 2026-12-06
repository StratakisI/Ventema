using MediatR;
using Ventema.Application.Common.Interfaces;

namespace Ventema.Application.Features.Auth;

public record RegisterCommand(
    string Email,
    string Password,
    string DisplayName,
    string PreferredLanguage = "el") : IRequest<AuthSessionResult>;

public class RegisterCommandHandler(IAuthService authService)
    : IRequestHandler<RegisterCommand, AuthSessionResult>
{
    public Task<AuthSessionResult> Handle(RegisterCommand request, CancellationToken cancellationToken) =>
        authService.RegisterAsync(
            request.Email.Trim(),
            request.Password,
            request.DisplayName.Trim(),
            request.PreferredLanguage,
            cancellationToken);
}

public record LoginCommand(string Email, string Password) : IRequest<AuthSessionResult>;

public class LoginCommandHandler(IAuthService authService)
    : IRequestHandler<LoginCommand, AuthSessionResult>
{
    public Task<AuthSessionResult> Handle(LoginCommand request, CancellationToken cancellationToken) =>
        authService.LoginAsync(request.Email.Trim(), request.Password, cancellationToken);
}

public record GoogleSignInCommand(string IdToken, string? PreferredLanguage = "el") : IRequest<AuthSessionResult>;

public class GoogleSignInCommandHandler(IAuthService authService)
    : IRequestHandler<GoogleSignInCommand, AuthSessionResult>
{
    public Task<AuthSessionResult> Handle(GoogleSignInCommand request, CancellationToken cancellationToken) =>
        authService.LoginWithGoogleAsync(request.IdToken, request.PreferredLanguage, cancellationToken);
}

public record RefreshTokenCommand(string RawRefreshToken) : IRequest<AuthSessionResult>;

public class RefreshTokenCommandHandler(IAuthService authService)
    : IRequestHandler<RefreshTokenCommand, AuthSessionResult>
{
    public Task<AuthSessionResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken) =>
        authService.RefreshAsync(request.RawRefreshToken, cancellationToken);
}

public record LogoutCommand(string? RawRefreshToken) : IRequest;

public class LogoutCommandHandler(IAuthService authService) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RawRefreshToken))
        {
            await authService.RevokeRefreshTokenAsync(request.RawRefreshToken, cancellationToken);
        }
    }
}
