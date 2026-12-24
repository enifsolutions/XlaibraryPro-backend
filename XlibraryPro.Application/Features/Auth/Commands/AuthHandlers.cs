using MediatR;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Application.Common.Security;
using XlibraryPro.Application.Features.Auth.DTOs;
using XlibraryPro.Application.Features.Loans;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Auth;

namespace XlibraryPro.Application.Features.Auth.Commands;

internal static class AuthResult
{
    public static AuthDto Create(LibrarianModel librarian, string refreshToken, ITokenService tokens)
        => new(
            tokens.CreateAccessToken(librarian),
            (int)tokens.AccessLifetime.TotalSeconds,
            refreshToken,
            new LibrarianDto(
                librarian.LibrarianId,
                $"{librarian.FirstName} {librarian.LastName}".Trim(),
                librarian.Email,
                librarian.RoleName,
                Permissions.Of(librarian)));
}

public class LoginHandler(IAuthRepository auth, IPasswordHasher hasher, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<LoginCommand, AuthDto?>
{
    public async Task<AuthDto?> Handle(LoginCommand cmd, CancellationToken ct)
    {
        var email = cmd.Email?.Trim();
        var password = cmd.Password;
        if (string.IsNullOrEmpty(email) || email.Length > 200 || string.IsNullOrEmpty(password) || password.Length > 200)
            return null;

        // The attempt is counted before the password is checked, so parallel guesses stay limited.
        var attempt = await auth.BeginLoginAsync(email, clock.LibraryNow(), ct);
        var matches = hasher.Verify(password, attempt?.PasswordHash);
        if (attempt is null || !matches)
            return null;

        var now = clock.LibraryNow();
        if (!await auth.CompleteLoginAsync(attempt.LibrarianId, now, ct))
            return null;

        var librarian = await auth.GetAsync(attempt.LibrarianId, ct);
        if (librarian is not { IsActive: true })
            return null;

        var refresh = tokens.CreateRefreshToken();
        var issued = await auth.IssueRefreshTokenAsync(
            librarian.LibrarianId, tokens.HashRefreshToken(refresh), now, now + tokens.RefreshLifetime, ct);
        return issued ? AuthResult.Create(librarian, refresh, tokens) : null;
    }
}

public class RefreshTokenHandler(IAuthRepository auth, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<RefreshTokenCommand, AuthDto?>
{
    public async Task<AuthDto?> Handle(RefreshTokenCommand cmd, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(cmd.RefreshToken) || cmd.RefreshToken.Length > 200)
            return null;

        var next = tokens.CreateRefreshToken();
        var now = clock.LibraryNow();
        var owner = await auth.RotateRefreshTokenAsync(
            tokens.HashRefreshToken(cmd.RefreshToken), tokens.HashRefreshToken(next), now, now + tokens.RefreshLifetime, ct);
        if (owner is null)
            return null;

        // Read again each time, so that a changed role takes effect here.
        var librarian = await auth.GetAsync(owner.Value, ct);
        return librarian is { IsActive: true } ? AuthResult.Create(librarian, next, tokens) : null;
    }
}

public class LogoutHandler(IAuthRepository auth, ITokenService tokens, TimeProvider clock)
    : IRequestHandler<LogoutCommand, bool>
{
    public async Task<bool> Handle(LogoutCommand cmd, CancellationToken ct)
        => !string.IsNullOrEmpty(cmd.RefreshToken) && cmd.RefreshToken.Length <= 200
           && await auth.RevokeRefreshTokenAsync(
               cmd.LibrarianId, tokens.HashRefreshToken(cmd.RefreshToken), clock.LibraryNow(), ct);
}
