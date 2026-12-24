using FluentValidation;

namespace XlibraryPro.Application.Features.Members.Commands.ActionMember;

/// <summary>Lengths match the tblmember columns. Messages never repeat the submitted value.</summary>
public class ActionMemberValidator : AbstractValidator<ActionMemberCommand>
{
    public ActionMemberValidator()
    {
        RuleFor(x => x.VAction).NotEmpty().Must(v => v is "ADD" or "UPDATE").WithMessage("VAction must be ADD or UPDATE");
        RuleFor(x => x.Id).GreaterThan(0).When(x => x.VAction == "UPDATE");
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.MiddleName).MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.DateOfBirth)
            .Must(d => d <= DateOnly.FromDateTime(DateTime.Now))
            .When(x => x.DateOfBirth.HasValue)
            .WithMessage("Date of birth cannot be in the future");
        RuleFor(x => x.Gender).MaximumLength(20);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(200).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.PhonePrimary).MaximumLength(30);
        RuleFor(x => x.PhoneSecondary).MaximumLength(30);
        RuleFor(x => x.MemberStatusId).GreaterThan(0);
        RuleFor(x => x.StudentBatchId).GreaterThan(0).When(x => x.StudentBatchId.HasValue);
        RuleFor(x => x.MembershipFee).InclusiveBetween(0m, 99_999_999.99m).When(x => x.MembershipFee.HasValue);
    }
}
