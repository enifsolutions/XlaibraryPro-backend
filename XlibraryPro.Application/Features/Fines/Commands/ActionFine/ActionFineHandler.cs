using FluentValidation;
using MediatR;
using XlibraryPro.Application.Features.Loans;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Fines;

namespace XlibraryPro.Application.Features.Fines.Commands.ActionFine;

/// <summary>
/// The fine rules are enforced by sp_action_fine, under a row lock. This validates the
/// input and turns the routine's reason code into a message for the librarian.
/// </summary>
public class ActionFineHandler(
    IFineRepository fines,
    IValidator<ActionFineCommand> validator,
    TimeProvider clock)
    : IRequestHandler<ActionFineCommand, ActionFineResult>
{
    private static readonly Dictionary<string, (string Field, string Message)> Refusals = new()
    {
        ["NO_FINE"]      = ("Id", "This fine does not exist"),
        ["ALREADY_PAID"] = ("Id", "This fine has already been paid"),
        ["WAIVED"]       = ("Id", "This fine has been waived"),
        ["NO_REASON"]    = ("Reason", "A reason is required to waive a fine"),
    };

    public async Task<ActionFineResult> Handle(ActionFineCommand cmd, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
            return new ActionFineResult(99, cmd.Id, validation.ToDictionary());

        var paying = cmd.VAction == "PAY";
        var write = new FineWriteModel(
            cmd.Id,
            clock.LibraryNow(),
            paying ? null : cmd.Reason?.Trim(),
            paying ? cmd.Notes : null);

        var outcome = await fines.ActionAsync(write, cmd.VAction!, ct);
        if (outcome.VOut == 1)
            return new ActionFineResult(1, cmd.Id);

        var (field, message) = Refusals.TryGetValue(outcome.Reason ?? "", out var refusal)
            ? refusal
            : ("Fine", "The fine could not be saved");
        return new ActionFineResult(99, cmd.Id, new Dictionary<string, string[]> { [field] = [message] });
    }
}
