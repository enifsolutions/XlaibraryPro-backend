using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using XlibraryPro.API.Security;
using XlibraryPro.Application.Features.Auth.Commands;
using XlibraryPro.Application.Features.Auth.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IMediator mediator, ICurrentLibrarian current) : ControllerBase
{
    public const string LoginRateLimit = "login";

    // POST api/auth/login  { "email": "...", "password": "..." }
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(LoginRateLimit)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(AuthDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd, ct);
        // One answer for every refusal, so that accounts cannot be discovered.
        return result is null
            ? Unauthorized(new { error = "Wrong email or password, or the account is locked." })
            : Ok(result);
    }

    // POST api/auth/refresh  { "refreshToken": "..." }
    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenCommand cmd, CancellationToken ct)
    {
        var result = await mediator.Send(cmd, ct);
        return result is null ? Unauthorized(new { error = "Please sign in again." }) : Ok(result);
    }

    // POST api/auth/logout  { "refreshToken": "..." }
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Logout([FromBody] LogoutCommand cmd, CancellationToken ct)
    {
        if (current.Id is not { } id)
            return Forbid();
        cmd.LibrarianId = id;
        return await mediator.Send(cmd, ct) ? NoContent() : BadRequest(new { success = false });
    }
}
