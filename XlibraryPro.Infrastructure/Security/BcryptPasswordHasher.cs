using XlibraryPro.Application.Common.Interfaces;

namespace XlibraryPro.Infrastructure.Security;

public class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 12;

    // Checked when there is no account, so that the answer takes as long as for a wrong password.
    private static readonly Lazy<string> NoAccount =
        new(() => BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"), WorkFactor));

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string? hash)
    {
        if (hash is null)
        {
            BCrypt.Net.BCrypt.Verify(password, NoAccount.Value);
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch (Exception e) when (e is BCrypt.Net.SaltParseException or ArgumentException or FormatException)
        {
            // A stored value that is not a BCrypt hash matches nothing.
            BCrypt.Net.BCrypt.Verify(password, NoAccount.Value);
            return false;
        }
    }
}
