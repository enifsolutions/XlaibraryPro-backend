using MediatR;

namespace XlibraryPro.Application.Features.BookCopies.Commands.ActionBookCopy;

/// <summary>
/// Adds, updates or withdraws a copy. The controller sets <see cref="Id"/> and <see cref="VAction"/>
/// from the route. The book and the barcode cannot change after the copy has been added.
/// </summary>
public record ActionBookCopyCommand : IRequest<ActionBookCopyResult>
{
    public long Id { get; init; }
    public long BookId { get; init; }
    public string? Barcode { get; init; }
    public long BookStatusId { get; init; }
    public long? ShelfTypeId { get; init; }
    public string? ShelfLocation { get; init; }
    public DateOnly? AcquisitionDate { get; init; }
    public decimal? PurchasePrice { get; init; }
    public string? Condition { get; init; }
    public string? Notes { get; init; }
    public string? VAction { get; init; }
}

/// <summary><see cref="Errors"/> is set only when the request was refused and nothing was written.</summary>
public record ActionBookCopyResult(int VOut, long BookCopiesId, IDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => VOut == 1;
}
