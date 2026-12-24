using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using XlibraryPro.Application.Common.Security;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Infrastructure.Security;

namespace XlibraryPro.API.Security;

public static class AuthenticationSetup
{
    public static IServiceCollection AddLibrarianAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        // Configured late, so that every configuration source has been added.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, configuration) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = JwtTokenService.Issuer,
                    ValidAudience = JwtTokenService.Audience,
                    IssuerSigningKey = JwtTokenService.SigningKey(configuration),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        services.AddAuthorization(options =>
        {
            // Every endpoint needs a signed-in librarian unless it says [AllowAnonymous].
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            foreach (var permission in Permissions.All)
                options.AddPolicy(permission, policy => policy.RequireClaim(Permissions.ClaimType, permission));
        });

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentLibrarian, CurrentLibrarian>();
        return services;
    }
}
