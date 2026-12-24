using FluentValidation;

namespace XlibraryPro.Application.Features.Loans.Commands.ActionLoan;

public class ActionLoanValidator : AbstractValidator<ActionLoanCommand>
{
    private static readonly string[] Actions = ["ISSUE", "RETURN", "RENEW"];

    public ActionLoanValidator()
    {
        RuleFor(x => x.VAction).Must(a => Actions.Contains(a)).WithMessage("Unknown action");
        RuleFor(x => x.Barcode).MaximumLength(100).WithMessage("The barcode is too long");

        When(x => x.VAction == "ISSUE", () =>
        {
            RuleFor(x => x.EntranceId).GreaterThan(0).WithMessage("Member is required");
            RuleFor(x => x.Barcode).NotEmpty().WithMessage("Barcode is required");
            RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes can be at most 500 characters");
        });
        When(x => x.VAction == "RETURN" && x.Id == 0, () =>
            RuleFor(x => x.Barcode).NotEmpty().WithMessage("Barcode is required"));
        When(x => x.VAction == "RENEW", () =>
            RuleFor(x => x.Id).GreaterThan(0).WithMessage("Loan is required"));
    }
}
