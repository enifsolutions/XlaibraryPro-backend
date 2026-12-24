using XlibraryPro.Domain.Models.Auth;

namespace XlibraryPro.Application.Common.Security;

/// <summary>One permission per tblrole column; each is also the name of an API policy.</summary>
public static class Permissions
{
    public const string ClaimType = "perm";

    public const string ManageBooks = "books";
    public const string ManageMembers = "members";
    public const string WaiveFines = "waive";
    public const string ManageStaff = "staff";

    public static readonly string[] All = [ManageBooks, ManageMembers, WaiveFines, ManageStaff];

    public static string[] Of(LibrarianModel librarian)
    {
        bool[] granted =
        [
            librarian.CanManageBooks, librarian.CanManageMembers,
            librarian.CanWaiveFines, librarian.CanManageStaff,
        ];
        return All.Where((_, index) => granted[index]).ToArray();
    }
}
