using XlibraryPro.Domain.Models.Auth;

namespace XlibraryPro.Application.Common.Interfaces;

public interface ITokenService
{
    TimeSpan AccessLifetime { get; }
    TimeSpan RefreshLifetime { get; }
    string CreateAccessToken(LibrarianModel librarian);
    string CreateRefreshToken();
    string HashRefreshToken(string token);
}
