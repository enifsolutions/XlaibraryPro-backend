using XlibraryPro.Domain.Models.BookCopies;

namespace XlibraryPro.Application.Features.BookCopies.DTOs;

public record BookCopyDto(
    long BookCopiesId,
    string? Barcode,
    long BookId,
    string BookTitle,
    string? BookType,
    long? BookStatusId,
    string? BookStatus,
    long? ShelfTypeId,
    string? ShelfType,
    string? ShelfLocation,
    DateOnly? AcquisitionDate,
    decimal? PurchasePrice,
    string? Condition,
    string? Notes,
    bool HasOpenLoan)
{
    public static BookCopyDto From(BookCopyModel c) => new(
        c.BookCopiesId, c.Barcode, c.BookId, c.BookTitle, c.BookType, c.BookStatusId, c.BookStatus,
        c.ShelfTypeId, c.ShelfType, c.ShelfLocation, c.AcquisitionDate, c.PurchasePrice, c.Condition,
        c.Notes, c.HasOpenLoan);
}
