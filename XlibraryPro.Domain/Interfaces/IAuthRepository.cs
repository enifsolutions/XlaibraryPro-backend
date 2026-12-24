using XlibraryPro.Domain.Models.Auth;

namespace XlibraryPro.Domain.Interfaces;

public interface IAuthRepository
{
    /// <summary>Counts an attempt. Null when the account is unknown, inactive or locked.</summary>
    Task<LoginAttempt?> BeginLoginAsync(string email, DateTime now, CancellationToken ct = default);

    Task<bool> CompleteLoginAsync(long librarianId, DateTime now, CancellationToken ct = default);

    Task<LibrarianModel?> GetAsync(long librarianId, CancellationToken ct = default);

    Task<bool> IssueRefreshTokenAsync(long librarianId, string hash, DateTime now, DateTime expires, CancellationToken ct = default);

    /// <summary>The owner's ID, or null when the token is refused.</summary>
    Task<long?> RotateRefreshTokenAsync(string hash, string newHash, DateTime now, DateTime expires, CancellationToken ct = default);

    Task<bool> RevokeRefreshTokenAsync(long librarianId, string hash, DateTime now, CancellationToken ct = default);
}
