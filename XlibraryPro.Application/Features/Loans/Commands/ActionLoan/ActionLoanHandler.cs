using FluentValidation;
using MediatR;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Loans;

namespace XlibraryPro.Application.Features.Loans.Commands.ActionLoan;

/// <summary>
/// The loan rules are enforced by sp_action_loan, under row locks. This validates the
/// input and turns the routine's reason code into a message for the librarian.
/// </summary>
public class ActionLoanHandler(
    ILoanRepository loans,
    IValidator<ActionLoanCommand> validator,
    TimeProvider clock)
    : IRequestHandler<ActionLoanCommand, ActionLoanResult>
{
    private static readonly Dictionary<string, (string Field, string Message)> Refusals = new()
    {
        ["NO_MEMBER"]         = ("EntranceId", "This member does not exist"),
        ["MEMBER_NOT_ACTIVE"] = ("EntranceId", "This member is not active"),
        ["LIMIT"]             = ("EntranceId", "This member already has the most books they may borrow"),
        ["NO_COPY"]           = ("Barcode", "No copy has this barcode"),
        ["COPY_REMOVED"]      = ("Barcode", "This copy has been removed"),
        ["BOOK_REMOVED"]      = ("Barcode", "This book has been removed from the catalogue"),
        ["ON_LOAN"]           = ("Barcode", "This copy is already on loan"),
        ["NOT_AVAILABLE"]     = ("Barcode", "This copy is not marked Available"),
        ["NOT_ON_LOAN"]       = ("Barcode", "This copy is not on loan"),
        ["NO_LOAN"]           = ("Id", "This loan does not exist"),
        ["ALREADY_RETURNED"]  = ("Id", "This loan has already been returned"),
        ["OVERDUE"]           = ("Id", "An overdue loan cannot be renewed. Return the book first"),
        ["NO_RENEWALS"]       = ("Id", "This loan has no renewals left"),
        ["NOT_LATER"]         = ("Id", "Renewing today would not move the due date"),
        ["NO_DUE_DATE"]       = ("Loan", "No due date could be found. Check the closed days"),
        ["NO_SETTINGS"]       = ("Loan", "The loan settings are missing"),
        ["STATUS_MISSING"]    = ("Loan", "The copy statuses Available and Issued must exist in Master Data"),
    };

    public async Task<ActionLoanResult> Handle(ActionLoanCommand cmd, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
            return new ActionLoanResult(99, cmd.Id, validation.ToDictionary());

        var issuing = cmd.VAction == "ISSUE";
        var write = new LoanWriteModel(
            issuing ? 0 : cmd.Id,
            issuing ? cmd.EntranceId : null,
            cmd.Barcode?.Trim(),
            clock.LibraryNow(),
            issuing ? cmd.Notes : null);

        var outcome = await loans.ActionAsync(write, cmd.VAction!, ct);
        if (outcome.VOut == 1)
            return new ActionLoanResult(1, outcome.LoanId);

        var (field, message) = Refusals.TryGetValue(outcome.Reason ?? "", out var refusal)
            ? refusal
            : ("Loan", "The loan could not be saved");
        return new ActionLoanResult(99, cmd.Id, new Dictionary<string, string[]> { [field] = [message] });
    }
}
