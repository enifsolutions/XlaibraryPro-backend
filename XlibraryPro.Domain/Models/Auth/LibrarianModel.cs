namespace XlibraryPro.Domain.Models.Auth;

public class LibrarianModel
{
    public long LibrarianId { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? RoleName { get; set; }
    public bool IsActive { get; set; }
    public bool CanManageBooks { get; set; }
    public bool CanManageMembers { get; set; }
    public bool CanWaiveFines { get; set; }
    public bool CanManageStaff { get; set; }
}

/// <summary>A counted sign-in attempt that may have its password checked.</summary>
public record LoginAttempt(long LibrarianId, string PasswordHash);
