using System.Data;
using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.BookCopies;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class BookCopyRepository(IConnectionFactory db) : IBookCopyRepository
{
    public async Task<IEnumerable<BookCopyModel>> GetAllAsync(CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<BookCopyModel>(
            new CommandDefinition("SELECT * FROM fn_get_all_book_copies()", cancellationToken: ct));
    }

    public async Task<IEnumerable<BookCopyModel>> GetByBookIdAsync(long bookId, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<BookCopyModel>(
            new CommandDefinition("SELECT * FROM fn_get_book_copies(@p_book_id)", new { p_book_id = bookId }, cancellationToken: ct));
    }

    public async Task<BookCopyModel?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<BookCopyModel>(
            new CommandDefinition("SELECT * FROM fn_get_book_copy(@p_book_copies_id)", new { p_book_copies_id = id }, cancellationToken: ct));
    }

    public async Task<BookCopyModel?> GetByBarcodeAsync(string barcode, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<BookCopyModel>(
            new CommandDefinition("SELECT * FROM fn_get_copy_by_barcode(@p_barcode)", new { p_barcode = barcode }, cancellationToken: ct));
    }

    public async Task<BookCopyActionOutcome> ActionAsync(BookCopyWriteModel copy, string vAction, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        var p = new DynamicParameters();
        p.Add("v_out",              0,                    DbType.Int32,   ParameterDirection.InputOutput);
        p.Add("p_id",               copy.BookCopiesId,    DbType.Int64,   ParameterDirection.InputOutput);
        p.Add("p_book_id",          copy.BookId,          DbType.Int64);
        p.Add("p_barcode",          copy.Barcode,         DbType.String);
        p.Add("p_book_status_id",   copy.BookStatusId,    DbType.Int64);
        p.Add("p_shelf_type_id",    copy.ShelfTypeId,     DbType.Int64);
        p.Add("p_shelf_location",   copy.ShelfLocation,   DbType.String);
        p.Add("p_acquisition_date", copy.AcquisitionDate, DbType.Date);
        p.Add("p_purchase_price",   copy.PurchasePrice,   DbType.Decimal);
        p.Add("p_condition",        copy.Condition,       DbType.String);
        p.Add("p_notes",            copy.Notes,           DbType.String);
        p.Add("p_action",           vAction);
        await conn.ExecuteAsync(new CommandDefinition(
            "sp_action_book_copy", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return new BookCopyActionOutcome(p.Get<int>("v_out"), p.Get<long?>("p_id") ?? 0);
    }
}
