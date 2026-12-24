using FluentValidation;

namespace XlibraryPro.Application.Features.Fines.Commands.ActionFine;

public class ActionFineValidator : AbstractValidator<ActionFineCommand>
{
    public ActionFineValidator()
    {
        RuleFor(x => x.VAction).Must(a => a is "PAY" or "WAIVE").WithMessage("Unknown action");
        RuleFor(x => x.Id).GreaterThan(0).WithMessage("Fine is required");

        When(x => x.VAction == "PAY", () =>
            RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes can be at most 500 characters"));
        When(x => x.VAction == "WAIVE", () =>
            RuleFor(x => x.Reason)
                .NotEmpty().WithMessage("A reason is required to waive a fine")
                .MaximumLength(300).WithMessage("The reason can be at most 300 characters"));
    }
}
