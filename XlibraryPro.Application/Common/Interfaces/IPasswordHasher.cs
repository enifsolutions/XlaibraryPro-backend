namespace XlibraryPro.Application.Common.Interfaces;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Takes the same time when there is no hash, so that unknown accounts cannot be told apart.</summary>
    bool Verify(string password, string? hash);
}
