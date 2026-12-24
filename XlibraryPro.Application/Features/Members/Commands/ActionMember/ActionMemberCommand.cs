using MediatR;

namespace XlibraryPro.Application.Features.Members.Commands.ActionMember;

/// <summary>Adds or updates a member. The controller sets <see cref="Id"/> and <see cref="VAction"/> from the route.</summary>
public record ActionMemberCommand : IRequest<ActionMemberResult>
{
    public long Id { get; init; }
    public string? FirstName { get; init; }
    public string? MiddleName { get; init; }
    public string? LastName { get; init; }
    public DateOnly? DateOfBirth { get; init; }
    public string? Gender { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public string? PhonePrimary { get; init; }
    public string? PhoneSecondary { get; init; }
    public long MemberStatusId { get; init; }
    public long? StudentBatchId { get; init; }
    public DateOnly? MembershipDate { get; init; }
    public decimal? MembershipFee { get; init; }
    public string? Notes { get; init; }
    public string? VAction { get; init; }
}

/// <summary><see cref="Errors"/> is set only when validation failed and nothing was written.</summary>
public record ActionMemberResult(int VOut, long EntranceId, IDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => VOut == 1;
}
