using Microsoft.IdentityModel.JsonWebTokens;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.API.Security;

/// <summary>The librarian named by the access token of the current request.</summary>
public class CurrentLibrarian(IHttpContextAccessor accessor) : ICurrentLibrarian
{
    public long? Id
        => long.TryParse(accessor.HttpContext?.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var id)
            ? id
            : null;
}
