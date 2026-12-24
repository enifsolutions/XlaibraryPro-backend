using FluentValidation;
using MediatR;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Members;

namespace XlibraryPro.Application.Features.Members.Commands.ActionMember;

/// <summary>Validates here because the MediatR pipeline has no validation step.</summary>
public class ActionMemberHandler(IMemberRepository repo, IValidator<ActionMemberCommand> validator)
    : IRequestHandler<ActionMemberCommand, ActionMemberResult>
{
    public async Task<ActionMemberResult> Handle(ActionMemberCommand cmd, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
            return new ActionMemberResult(99, cmd.Id, validation.ToDictionary());

        var member = new MemberWriteModel(
            cmd.FirstName!.Trim(),
            Clean(cmd.MiddleName),
            cmd.LastName!.Trim(),
            cmd.DateOfBirth,
            Clean(cmd.Gender),
            Clean(cmd.Email),
            Clean(cmd.Address),
            Clean(cmd.PhonePrimary),
            Clean(cmd.PhoneSecondary),
            cmd.MemberStatusId,
            cmd.StudentBatchId,
            cmd.MembershipDate,
            cmd.MembershipFee,
            Clean(cmd.Notes));

        var outcome = await repo.ActionAsync(cmd.Id, member, cmd.VAction!, ct);
        return new ActionMemberResult(outcome.VOut, outcome.EntranceId);
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
