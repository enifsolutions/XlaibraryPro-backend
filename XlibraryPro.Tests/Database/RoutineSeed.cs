using Dapper;
using FluentAssertions;
using Npgsql;

namespace XlibraryPro.Tests.Database;

/// <summary>One linked row per table, created through the write routines.</summary>
internal sealed class RoutineSeed
{
    public required NpgsqlConnection Db { get; init; }
    public string Tag { get; } = TestDatabase.Unique("seed");

    public long LanguageId, BookTypeId, BookStatusId, ShelfTypeId, DeweyId, PublisherId, AuthorId,
        GenreId, LoanStatusId, MemberStatusId, ColourCodeId, BatchId, BookId, CopyId, MemberId;

    public string Barcode => $"BC-{Tag}";

    public async Task ActionAsync(string call, object args)
        => (await Db.ExecuteScalarAsync<int>(call, args)).Should().Be(1, call);

    private Task<long> IdAsync(string table, string key, string column, object value)
        => Db.QuerySingleAsync<long>($"SELECT {key} FROM {table} WHERE {column} = @value", new { value });

    public static async Task<RoutineSeed> CreateAsync(NpgsqlConnection db)
    {
        var s = new RoutineSeed { Db = db };
        var tag = s.Tag;

        // The read functions count copies with the status named exactly 'Available'.
        await s.ActionAsync("CALL sp_action_book_status(0, 0, @v, 'ADD')", new { v = "Available" });
        s.BookStatusId = await db.ExecuteScalarAsync<long>(
            "SELECT max(book_status_id) FROM tblbook_status WHERE book_status = 'Available'");

        await s.ActionAsync("CALL sp_action_language(0, 0, @tag, 'ADD')", new { tag });
        s.LanguageId = await s.IdAsync("tbllanguage", "language_id", "language", tag);

        await s.ActionAsync("CALL sp_action_book_type(0, 0, @tag, 'ADD')", new { tag });
        s.BookTypeId = await s.IdAsync("tblbook_type", "book_type_id", "book_type", tag);

        await s.ActionAsync("CALL sp_action_shelf_type(0, 0, @tag, 'ADD')", new { tag });
        s.ShelfTypeId = await s.IdAsync("tblshelf_type", "shelf_type_id", "shelf_type", tag);

        await s.ActionAsync("CALL sp_action_dewey_class(0, 0, @number, @tag, 'ADD')", new { number = tag, tag });
        s.DeweyId = await s.IdAsync("tbldewey_class", "dewey_id", "dewey_number", tag);

        await s.ActionAsync("CALL sp_action_publisher(0, 0, @tag, 'ADD')", new { tag });
        s.PublisherId = await s.IdAsync("tblpublisher", "publisher_id", "publisher_name", tag);

        await s.ActionAsync(
            "CALL sp_action_author(0, 0, @tag, NULL, 'Writer', @born, NULL, NULL, 'ADD')",
            new { tag, born = new DateOnly(1950, 1, 2) });
        s.AuthorId = await s.IdAsync("tblauthor", "author_id", "first_name", tag);

        await s.ActionAsync("CALL sp_action_genre(0, 0, @tag, 'ADD')", new { tag });
        s.GenreId = await s.IdAsync("tblgenre_form", "genre_form_id", "genre_form_name", tag);

        await s.ActionAsync("CALL sp_action_loan_status(0, 0, @tag, 'ADD')", new { tag });
        s.LoanStatusId = await s.IdAsync("tblloan_status", "loan_status_id", "loan_status", tag);

        await s.ActionAsync("CALL sp_action_member_status(0, 0, @tag, 'ADD')", new { tag });
        s.MemberStatusId = await s.IdAsync("tblmember_status", "member_status_id", "status", tag);

        await s.ActionAsync("CALL sp_action_colour_code(0, 0, @tag, 1, 'ADD')", new { tag });
        s.ColourCodeId = await s.IdAsync("tblcolour_code", "colour_code_id", "colour", tag);

        await s.ActionAsync("CALL sp_action_student_batch(0, 0, @tag, 2025, @colour, 4, 'ADD')",
            new { tag, colour = s.ColourCodeId });
        s.BatchId = await s.IdAsync("tblstudent_batch", "student_batch_id", "batch_name", tag);

        await s.ActionAsync(
            "CALL sp_action_member(0, 0, @tag, NULL, 'Member', '2010-05-04', 'Female', @email, 'Kandy', '0771234567', NULL, @status, @batch, '2025-01-15', 500, NULL, 'ADD')",
            new { tag, email = $"{tag}@example.test", status = s.MemberStatusId, batch = s.BatchId });
        s.MemberId = await s.IdAsync("tblmember", "entrance_id", "first_name", tag);

        await s.ActionAsync(
            "CALL sp_action_book(0, 0, @tag, 'About', @isbn, 10, @lang, @type, @dewey, @publisher, 'Colombo', '2024', 2024, '1st', NULL, '/c.jpg', 'ADD')",
            new { tag, isbn = tag[..15], lang = s.LanguageId, type = s.BookTypeId, dewey = s.DeweyId, publisher = s.PublisherId });
        s.BookId = await s.IdAsync("tblbook", "book_id", "title", tag);

        await s.ActionAsync(
            "CALL sp_action_book_copy(0, 0, @book, @barcode, @status, @shelf, 'A1', @acquired, 450, 'Good', NULL, 'ADD')",
            new { book = s.BookId, barcode = s.Barcode, status = s.BookStatusId, shelf = s.ShelfTypeId, acquired = new DateOnly(2024, 3, 1) });
        s.CopyId = await s.IdAsync("tblbook_copies", "book_copies_id", "barcode_id", s.Barcode);

        await s.ActionAsync("CALL sp_action_book_author(0, @book, @author, 'Author', 'ADD')",
            new { book = s.BookId, author = s.AuthorId });
        await s.ActionAsync("CALL sp_action_book_genre(0, @book, @genre, 'ADD')",
            new { book = s.BookId, genre = s.GenreId });

        return s;
    }
}
