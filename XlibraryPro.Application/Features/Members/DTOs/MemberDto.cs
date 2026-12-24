using XlibraryPro.Domain.Models.Members;

namespace XlibraryPro.Application.Features.Members.DTOs;

/// <summary>A member in a list. No face data is ever returned, only whether a face vector is stored.</summary>
public class MemberDto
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

    public static MemberDto From(MemberModel model) => Copy(model, new MemberDto());

    protected static T Copy<T>(MemberModel model, T dto) where T : MemberDto
    {
        dto.EntranceId       = model.EntranceId;
        dto.FirstName        = model.FirstName;
        dto.MiddleName       = model.MiddleName;
        dto.LastName         = model.LastName;
        dto.PhonePrimary     = model.PhonePrimary;
        dto.MemberStatusId   = model.MemberStatusId;
        dto.MemberStatus     = model.MemberStatus;
        dto.StudentBatchId   = model.StudentBatchId;
        dto.BatchName        = model.BatchName;
        dto.SchoolYear       = model.SchoolYear;
        dto.Colour           = model.Colour;
        dto.MaxBooksAllowed  = model.MaxBooksAllowed;
        dto.MembershipDate   = model.MembershipDate;
        dto.MembershipFee    = model.MembershipFee;
        dto.FaceVectorStored = model.FaceVectorStored;
        return dto;
    }
}

/// <summary>One member with the personal details needed to edit them.</summary>
public class MemberDetailDto : MemberDto
{
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? PhoneSecondary { get; set; }
    public string? Notes { get; set; }

    public static MemberDetailDto From(MemberDetailModel model)
    {
        var dto = Copy(model, new MemberDetailDto());
        dto.DateOfBirth    = model.DateOfBirth;
        dto.Gender         = model.Gender;
        dto.Email          = model.Email;
        dto.Address        = model.Address;
        dto.PhoneSecondary = model.PhoneSecondary;
        dto.Notes          = model.Notes;
        return dto;
    }
}
