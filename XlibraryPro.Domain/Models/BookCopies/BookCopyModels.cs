namespace XlibraryPro.Domain.Models.BookCopies;

/// <summary>One row of vw_book_copy.</summary>
public class BookCopyModel
{
    public long      BookCopiesId    { get; set; }
    public string?   Barcode         { get; set; }
    public long      BookId          { get; set; }
    public string    BookTitle       { get; set; } = string.Empty;
    public string?   BookType        { get; set; }
    public long?     BookStatusId    { get; set; }
    public string?   BookStatus      { get; set; }
    public long?     ShelfTypeId     { get; set; }
    public string?   ShelfType       { get; set; }
    public string?   ShelfLocation   { get; set; }
    public DateOnly? AcquisitionDate { get; set; }
    public decimal?  PurchasePrice   { get; set; }
    public string?   Condition       { get; set; }
    public string?   Notes           { get; set; }
    public bool      IsActive        { get; set; }
    public bool      BookIsActive    { get; set; }
    public bool      HasOpenLoan     { get; set; }
}

/// <summary>Values for sp_action_book_copy. Only <see cref="BookCopiesId"/> matters for DELETE.</summary>
public record BookCopyWriteModel(
    long BookCopiesId,
    long? BookId = null,
    string? Barcode = null,
    long? BookStatusId = null,
    long? ShelfTypeId = null,
    string? ShelfLocation = null,
    DateOnly? AcquisitionDate = null,
    decimal? PurchasePrice = null,
    string? Condition = null,
    string? Notes = null);

public record BookCopyActionOutcome(int VOut, long BookCopiesId);
