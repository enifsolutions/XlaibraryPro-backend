using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Application.Common.Security;
using XlibraryPro.Domain.Models.Auth;

namespace XlibraryPro.Infrastructure.Security;

public class JwtTokenService : ITokenService
{
    public const string Issuer = "xlibrary-api";
    public const string Audience = "xlibrary-web";

    private readonly TimeProvider _clock;

    public JwtTokenService(IConfiguration configuration, TimeProvider clock)
    {
        _clock = clock;
        Key = SigningKey(configuration);
    }

    public SymmetricSecurityKey Key { get; }
    public TimeSpan AccessLifetime => TimeSpan.FromMinutes(15);
    public TimeSpan RefreshLifetime => TimeSpan.FromDays(7);

    public static SymmetricSecurityKey SigningKey(IConfiguration configuration)
    {
        var value = configuration["Jwt:SigningKey"];
        if (value is null || Encoding.UTF8.GetByteCount(value) < 32)
            throw new InvalidOperationException(
                "Jwt:SigningKey is missing or shorter than 32 bytes. Set it in user secrets or the environment.");
        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(value));
    }

    public string CreateAccessToken(LibrarianModel librarian)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, librarian.LibrarianId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        claims.AddRange(Permissions.Of(librarian).Select(p => new Claim(Permissions.ClaimType, p)));

        var now = _clock.GetUtcNow().UtcDateTime;
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = now,
            NotBefore = now,
            Expires = now + AccessLifetime,
            SigningCredentials = new SigningCredentials(Key, SecurityAlgorithms.HmacSha256),
        });
    }

    public string CreateRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public string HashRefreshToken(string token)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
