using FluentValidation;
using MediatR;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Interfaces.IMasterData;
using XlibraryPro.Domain.Models.BookCopies;

namespace XlibraryPro.Application.Features.BookCopies.Commands.ActionBookCopy;

/// <summary>
/// Validates here because the MediatR pipeline has no validation step for this feature.
/// The checks give readable messages; sp_action_book_copy enforces the same rules.
/// </summary>
public class ActionBookCopyHandler(
    IBookCopyRepository copies,
    IBookRepository books,
    IBookStatusRepository statuses,
    IValidator<ActionBookCopyCommand> validator)
    : IRequestHandler<ActionBookCopyCommand, ActionBookCopyResult>
{
    private const string Issued = "Issued";

    public async Task<ActionBookCopyResult> Handle(ActionBookCopyCommand cmd, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
            return new ActionBookCopyResult(99, cmd.Id, validation.ToDictionary());

        var adding = cmd.VAction == "ADD";
        var barcode = Clean(cmd.Barcode);
        BookCopyModel? existing = null;

        if (adding)
        {
            if (!await books.ExistsAsync(cmd.BookId, ct))
                return Refuse(cmd, "BookId", "This book is not in the catalogue");
            if (await copies.GetByBarcodeAsync(barcode!, ct) is not null)
                return Refuse(cmd, "Barcode", "This barcode is already in use");
        }
        else
        {
            existing = await copies.GetByIdAsync(cmd.Id, ct);
            if (existing is null)
                return Refuse(cmd, "Id", "This copy does not exist");
        }

        if (cmd.VAction == "DELETE")
        {
            return existing!.HasOpenLoan
                ? Refuse(cmd, "Id", "This copy is on loan and cannot be removed")
                : await SaveAsync(new BookCopyWriteModel(cmd.Id), cmd.VAction, ct);
        }

        if (existing is not null)
        {
            if (cmd.BookId != 0 && cmd.BookId != existing.BookId)
                return Refuse(cmd, "BookId", "The book of a copy cannot be changed");
            // A barcode stored by the older procedure may still carry spaces.
            if (barcode is not null && barcode != existing.Barcode?.Trim())
                return Refuse(cmd, "Barcode", "The barcode of a copy cannot be changed");
        }

        var status = (await statuses.GetAllAsync(ct)).FirstOrDefault(s => s.BookStatusId == cmd.BookStatusId);
        if (status is null)
            return Refuse(cmd, "BookStatusId", "Unknown status");

        if (existing?.BookStatusId != cmd.BookStatusId)
        {
            if (string.Equals(status.BookStatus, Issued, StringComparison.OrdinalIgnoreCase))
                return Refuse(cmd, "BookStatusId", "The status Issued is set by issuing a loan");
            if (existing?.HasOpenLoan == true)
                return Refuse(cmd, "BookStatusId", "The status of a copy on loan cannot be changed");
        }

        var copy = new BookCopyWriteModel(
            adding ? 0 : cmd.Id,
            adding ? cmd.BookId : existing!.BookId,
            adding ? barcode : existing!.Barcode,
            cmd.BookStatusId,
            cmd.ShelfTypeId,
            Clean(cmd.ShelfLocation),
            cmd.AcquisitionDate,
            cmd.PurchasePrice,
            cmd.Condition,
            Clean(cmd.Notes));

        return await SaveAsync(copy, cmd.VAction!, ct);
    }

    private async Task<ActionBookCopyResult> SaveAsync(BookCopyWriteModel copy, string vAction, CancellationToken ct)
    {
        var outcome = await copies.ActionAsync(copy, vAction, ct);
        return new ActionBookCopyResult(outcome.VOut, outcome.BookCopiesId);
    }

    private static ActionBookCopyResult Refuse(ActionBookCopyCommand cmd, string field, string message)
        => new(99, cmd.Id, new Dictionary<string, string[]> { [field] = [message] });

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
