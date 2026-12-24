using MediatR;
using XlibraryPro.Application.Features.Auth.DTOs;

namespace XlibraryPro.Application.Features.Auth.Commands;

// Classes, not records: a record's ToString would put the password or token into a log line.

/// <summary>Null result: refused. Why is never said.</summary>
public sealed class LoginCommand : IRequest<AuthDto?>
{
    public string? Email { get; init; }
    public string? Password { get; init; }
}

public sealed class RefreshTokenCommand : IRequest<AuthDto?>
{
    public string? RefreshToken { get; init; }
}

/// <summary>The controller sets <see cref="LibrarianId"/> from the access token.</summary>
public sealed class LogoutCommand : IRequest<bool>
{
    public long LibrarianId { get; set; }
    public string? RefreshToken { get; init; }
}
