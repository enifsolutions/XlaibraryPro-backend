using System.Data;
using System.Data.Common;
using Dapper;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Infrastructure.Persistence;

internal static class LibrarianConnection
{
    /// <summary>
    /// Opens the connection and tells the database who is writing; the triggers of 0009 record it.
    /// The connection stays open so that the write that follows uses the same session.
    /// </summary>
    public static async Task OpenAsAsync(this IDbConnection conn, ICurrentLibrarian? librarian, CancellationToken ct)
    {
        await ((DbConnection)conn).OpenAsync(ct);
        await conn.ExecuteAsync(new CommandDefinition(
            "SELECT set_config('xlib.librarian_id', @id, false)",
            new { id = librarian?.Id?.ToString() ?? "" },
            cancellationToken: ct));
    }
}
