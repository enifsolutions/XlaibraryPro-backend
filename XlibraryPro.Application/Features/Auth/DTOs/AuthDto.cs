namespace XlibraryPro.Application.Features.Auth.DTOs;

public record LibrarianDto(long Id, string Name, string Email, string? Role, string[] Permissions);

/// <summary><see cref="ExpiresIn"/> is the access token's lifetime in seconds.</summary>
public record AuthDto(string AccessToken, int ExpiresIn, string RefreshToken, LibrarianDto User);
