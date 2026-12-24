namespace XlibraryPro.Domain.Models.Members;

/// <summary>A row of fn_get_all_members / fn_search_members.</summary>
public class MemberModel
{
    public long EntranceId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = string.Empty;
    public string? PhonePrimary { get; set; }
    public long? MemberStatusId { get; set; }
    public string? MemberStatus { get; set; }
    public long? StudentBatchId { get; set; }
    public string? BatchName { get; set; }
    public int? SchoolYear { get; set; }
    public string? Colour { get; set; }
    public int? MaxBooksAllowed { get; set; }
    public DateOnly? MembershipDate { get; set; }
    public decimal? MembershipFee { get; set; }
    public bool FaceVectorStored { get; set; }
}

/// <summary>The row of fn_get_member.</summary>
public class MemberDetailModel : MemberModel
{
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? PhoneSecondary { get; set; }
    public string? Notes { get; set; }
}

/// <summary>The editable columns written by sp_action_member.</summary>
public record MemberWriteModel(
    string FirstName,
    string? MiddleName,
    string LastName,
    DateOnly? DateOfBirth,
    string? Gender,
    string? Email,
    string? Address,
    string? PhonePrimary,
    string? PhoneSecondary,
    long MemberStatusId,
    long? StudentBatchId,
    DateOnly? MembershipDate,
    decimal? MembershipFee,
    string? Notes);

/// <summary>v_out of sp_action_member (1 ok, 99 error) and the member's ID.</summary>
public record MemberActionOutcome(int VOut, long EntranceId);
