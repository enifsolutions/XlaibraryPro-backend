using Dapper;
using FluentAssertions;

namespace XlibraryPro.Tests.Database;

/// <summary>Book copy rules of migration 0005. Each case is rolled back.</summary>
[Collection(DatabaseCollection.Name)]
public class BookCopyRoutineTests(TestDatabase database)
{
    [Fact]
    public async Task Migration_TrimsStoredBarcodesWhereNothingCollides()
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var s = await RoutineSeed.CreateAsync(connection);

        Task<long> Insert(string barcode) => connection.ExecuteScalarAsync<long>(
            "INSERT INTO tblbook_copies (book_copies_id, book_id, barcode_id, book_status_id) " +
            "VALUES (generate_id('seq_book_copies'), @book, @barcode, @status) RETURNING book_copies_id",
            new { book = s.BookId, barcode, status = s.BookStatusId });
        Task<string> Stored(long id) => connection.QuerySingleAsync<string>(
            "SELECT barcode_id FROM tblbook_copies WHERE book_copies_id = @id", new { id });
        Task<int> Save(long id, string barcode) => connection.ExecuteScalarAsync<int>(
            "CALL sp_action_book_copy(0, @id, NULL, @barcode, @status, NULL, NULL, NULL, NULL, 'Good', NULL, 'UPDATE')",
            new { id, barcode, status = s.BookStatusId });

        var alone = await Insert($"  {s.Tag}-a ");
        var taken = await Insert($" {s.Barcode} ");
        var first = await Insert($" {s.Tag}-b");
        var second = await Insert($"{s.Tag}-b ");

        // Twice, because every replay of the migrations runs it again.
        var script = await MigrationBodyAsync("0005_book_copies.sql");
        await connection.ExecuteAsync(script);
        await connection.ExecuteAsync(script);

        (await Stored(alone)).Should().Be($"{s.Tag}-a");
        (await Stored(taken)).Should().Be($" {s.Barcode} ");
        (await Stored(s.CopyId)).Should().Be(s.Barcode);
        (await Stored(first)).Should().Be($"{s.Tag}-b");
        (await Stored(second)).Should().Be($"{s.Tag}-b ");
        (await connection.ExecuteScalarAsync<long>(
            "SELECT book_copies_id FROM fn_get_copy_by_barcode(@barcode)", new { barcode = $"{s.Tag}-a" }))
            .Should().Be(alone);

        // A copy that had to keep its spaces can still be edited, but not renamed.
        (await Save(taken, s.Barcode)).Should().Be(1);
        (await Save(second, $"{s.Tag}-b")).Should().Be(1);
        (await Save(taken, $"{s.Barcode}-2")).Should().Be(99);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task OpenLoan_IsReportedByTheViewAndEveryRead()
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var s = await RoutineSeed.CreateAsync(connection);

        async Task ShouldReport(bool onLoan)
        {
            foreach (var source in Reads(s).Append($"vw_book_copy"))
            {
                (await connection.QuerySingleAsync<bool>(
                    $"SELECT has_open_loan FROM {source} WHERE book_copies_id = {s.CopyId}"))
                    .Should().Be(onLoan, source);
            }
        }

        await ShouldReport(false);
        await connection.ExecuteAsync(
            "INSERT INTO tblloan (due_date, book_copies_id, entrance_id) VALUES (now(), @copy, @member)",
            new { copy = s.CopyId, member = s.MemberId });
        await ShouldReport(true);
        await connection.ExecuteAsync(
            "UPDATE tblloan SET return_date = now() WHERE book_copies_id = @copy", new { copy = s.CopyId });
        await ShouldReport(false);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task CopiesOfARemovedBook_AreHidden()
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        var s = await RoutineSeed.CreateAsync(connection);

        Task<long> Count(string source) => connection.ExecuteScalarAsync<long>(
            $"SELECT count(*) FROM {source} WHERE book_copies_id = {s.CopyId}");

        foreach (var source in Reads(s).Take(3))
            (await Count(source)).Should().Be(1, source);

        await s.ActionAsync(
            $"CALL sp_action_book(0, {s.BookId}, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 'DELETE')",
            new { });

        foreach (var source in Reads(s).Take(3))
            (await Count(source)).Should().Be(0, source);
        // The copy itself stays, so that its barcode remains reserved.
        (await Count($"fn_get_copy_by_barcode('{s.Barcode}')")).Should().Be(1);

        await transaction.RollbackAsync();
    }

    private static string[] Reads(RoutineSeed s) =>
    [
        "fn_get_all_book_copies()",
        $"fn_get_book_copies({s.BookId})",
        $"fn_get_book_copy({s.CopyId})",
        $"fn_get_copy_by_barcode('{s.Barcode}')",
    ];

    /// <summary>The migration without its own BEGIN and COMMIT, so that it can be rolled back.</summary>
    private static async Task<string> MigrationBodyAsync(string name)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "db", "migrations", name)))
            folder = folder.Parent;

        folder.Should().NotBeNull("the migrations are part of the repository");
        var lines = await File.ReadAllLinesAsync(Path.Combine(folder!.FullName, "db", "migrations", name));
        return string.Join('\n', lines.Where(line => line is not ("BEGIN;" or "COMMIT;")));
    }
}
