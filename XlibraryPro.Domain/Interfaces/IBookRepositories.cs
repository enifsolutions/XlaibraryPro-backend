using XlibraryPro.Domain.Entities;
using XlibraryPro.Domain.Models;
using XlibraryPro.Domain.Models.BookCopies;


namespace XlibraryPro.Domain.Interfaces;

// ── Book ─────────────────────────────────────────────────────────────────────

public interface IBookRepository
{
    Task<Book?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<Book?> GetByIdWithDetailsAsync(long id, CancellationToken ct = default);
    Task<Book?> GetByIsbnAsync(string isbn, CancellationToken ct = default);
    Task<IEnumerable<Book>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<Book>> SearchAsync(string searchTerm, CancellationToken ct = default);
    Task<IEnumerable<Book>> GetByAuthorAsync(long authorId, CancellationToken ct = default);
    Task<IEnumerable<Book>> GetByGenreAsync(long genreId, CancellationToken ct = default);
    Task<IEnumerable<Book>> GetByPublisherAsync(long publisherId, CancellationToken ct = default);
    Task<IEnumerable<Book>> GetByDeweyClassAsync(long deweyId, CancellationToken ct = default);
    Task<long> AddAsync(Book book, CancellationToken ct = default);
    Task UpdateAsync(Book book, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
    Task<bool> ExistsAsync(long id, CancellationToken ct = default);
    Task<bool> IsbnExistsAsync(string isbn, long? excludeBookId = null, CancellationToken ct = default);
    Task<IEnumerable<BookAuthorModel>> GetAuthorsAsync(long bookId, CancellationToken ct = default);
    Task<IEnumerable<BookGenreModel>> GetGenresAsync(long bookId, CancellationToken ct = default);
    Task SyncAuthorsAsync(long bookId, IEnumerable<long> authorIds, CancellationToken ct = default);
    Task SyncGenresAsync(long bookId, IEnumerable<long> genreIds, CancellationToken ct = default);
}

// ── BookCopy ──────────────────────────────────────────────────────────────────

public interface IBookCopyRepository
{
    Task<IEnumerable<BookCopyModel>> GetAllAsync(CancellationToken ct = default);
    Task<IEnumerable<BookCopyModel>> GetByBookIdAsync(long bookId, CancellationToken ct = default);
    Task<BookCopyModel?> GetByIdAsync(long id, CancellationToken ct = default);
    /// <summary>Also returns a withdrawn copy: its barcode stays reserved.</summary>
    Task<BookCopyModel?> GetByBarcodeAsync(string barcode, CancellationToken ct = default);
    Task<BookCopyActionOutcome> ActionAsync(BookCopyWriteModel copy, string vAction, CancellationToken ct = default);
}