using Dapper;
using FluentAssertions;

namespace XlibraryPro.Tests.Database;

/// <summary>Calls every routine in the schema against PostgreSQL. Each case is rolled back.</summary>
[Collection(DatabaseCollection.Name)]
public class RoutineTests(TestDatabase database)
{
    private static readonly Dictionary<string, Func<RoutineSeed, Task>> Cases = new()
    {
        // lists
        ["fn_get_all_authors"]         = s => Contains(s, "fn_get_all_authors()", "author_id", s.AuthorId),
        ["fn_get_authors"]             = s => Contains(s, "fn_get_authors()", "author_id", s.AuthorId),
        ["fn_get_all_book_statuses"]   = s => Contains(s, "fn_get_all_book_statuses()", "book_status_id", s.BookStatusId),
        ["fn_get_book_statuses"]       = s => Contains(s, "fn_get_book_statuses()", "book_status_id", s.BookStatusId),
        ["fn_get_all_book_types"]      = s => Contains(s, "fn_get_all_book_types()", "book_type_id", s.BookTypeId),
        ["fn_get_book_types"]          = s => Contains(s, "fn_get_book_types()", "book_type_id", s.BookTypeId),
        ["fn_get_all_colour_codes"]    = s => Contains(s, "fn_get_all_colour_codes()", "colour_code_id", s.ColourCodeId),
        ["fn_get_all_dewey_classes"]   = s => Contains(s, "fn_get_all_dewey_classes()", "dewey_id", s.DeweyId),
        ["fn_get_dewey_classes"]       = s => Contains(s, "fn_get_dewey_classes()", "dewey_id", s.DeweyId),
        ["fn_get_all_genres"]          = s => Contains(s, "fn_get_all_genres()", "genre_form_id", s.GenreId),
        ["fn_get_genres"]              = s => Contains(s, "fn_get_genres()", "genre_form_id", s.GenreId),
        ["fn_get_all_languages"]       = s => Contains(s, "fn_get_all_languages()", "language_id", s.LanguageId),
        ["fn_get_languages"]           = s => Contains(s, "fn_get_languages()", "language_id", s.LanguageId),
        ["fn_get_all_loan_statuses"]   = s => Contains(s, "fn_get_all_loan_statuses()", "loan_status_id", s.LoanStatusId),
        ["fn_get_all_member_statuses"] = s => Contains(s, "fn_get_all_member_statuses()", "member_status_id", s.MemberStatusId),
        ["fn_get_all_publishers"]      = s => Contains(s, "fn_get_all_publishers()", "publisher_id", s.PublisherId),
        ["fn_get_publishers"]          = s => Contains(s, "fn_get_publishers()", "publisher_id", s.PublisherId),
        ["fn_get_all_shelf_types"]     = s => Contains(s, "fn_get_all_shelf_types()", "shelf_type_id", s.ShelfTypeId),
        ["fn_get_shelf_types"]         = s => Contains(s, "fn_get_shelf_types()", "shelf_type_id", s.ShelfTypeId),
        ["fn_get_all_student_batches"] = s => Contains(s, "fn_get_all_student_batches()", "student_batch_id", s.BatchId),

        // by id
        ["fn_get_author"]        = s => Contains(s, $"fn_get_author({s.AuthorId})", "author_id", s.AuthorId),
        ["fn_get_book_status"]   = s => Contains(s, $"fn_get_book_status({s.BookStatusId})", "book_status_id", s.BookStatusId),
        ["fn_get_book_type"]     = s => Contains(s, $"fn_get_book_type({s.BookTypeId})", "book_type_id", s.BookTypeId),
        ["fn_get_colour_code"]   = s => Contains(s, $"fn_get_colour_code({s.ColourCodeId})", "colour_code_id", s.ColourCodeId),
        ["fn_get_dewey_class"]   = s => Contains(s, $"fn_get_dewey_class({s.DeweyId})", "dewey_id", s.DeweyId),
        ["fn_get_genre"]         = s => Contains(s, $"fn_get_genre({s.GenreId})", "genre_form_id", s.GenreId),
        ["fn_get_language"]      = s => Contains(s, $"fn_get_language({s.LanguageId})", "language_id", s.LanguageId),
        ["fn_get_loan_status"]   = s => Contains(s, $"fn_get_loan_status({s.LoanStatusId})", "loan_status_id", s.LoanStatusId),
        ["fn_get_member_status"] = s => Contains(s, $"fn_get_member_status({s.MemberStatusId})", "member_status_id", s.MemberStatusId),
        ["fn_get_publisher"]     = s => Contains(s, $"fn_get_publisher({s.PublisherId})", "publisher_id", s.PublisherId),
        ["fn_get_shelf_type"]    = s => Contains(s, $"fn_get_shelf_type({s.ShelfTypeId})", "shelf_type_id", s.ShelfTypeId),
        ["fn_get_student_batch"] = s => Contains(s, $"fn_get_student_batch({s.BatchId})", "student_batch_id", s.BatchId),

        // books and copies
        ["fn_get_book"]               = s => Contains(s, $"fn_get_book({s.BookId})", "id", s.BookId),
        ["fn_get_books"]              = s => Contains(s, "fn_get_books()", "book_id", s.BookId),
        ["fn_get_books_list"]         = s => Contains(s, "fn_get_books_list()", "id", s.BookId),
        ["fn_get_book_authors"]       = s => Contains(s, $"fn_get_book_authors({s.BookId})", "author_id", s.AuthorId),
        ["fn_get_book_genres"]        = s => Contains(s, $"fn_get_book_genres({s.BookId})", "genre_form_id", s.GenreId),
        ["fn_get_books_by_author"]    = s => Contains(s, $"fn_get_books_by_author({s.AuthorId})", "book_id", s.BookId),
        ["fn_get_books_by_dewey"]     = s => Contains(s, $"fn_get_books_by_dewey({s.DeweyId})", "book_id", s.BookId),
        ["fn_get_books_by_genre"]     = s => Contains(s, $"fn_get_books_by_genre({s.GenreId})", "book_id", s.BookId),
        ["fn_get_books_by_publisher"] = s => Contains(s, $"fn_get_books_by_publisher({s.PublisherId})", "book_id", s.BookId),
        ["fn_get_book_copies"]        = s => Contains(s, $"fn_get_book_copies({s.BookId})", "book_copies_id", s.CopyId),
        ["fn_get_all_book_copies"]    = s => Contains(s, "fn_get_all_book_copies()", "book_copies_id", s.CopyId),
        ["fn_get_book_copy"]          = s => Contains(s, $"fn_get_book_copy({s.CopyId})", "book_copies_id", s.CopyId),
        ["fn_get_available_copies"]   = s =>Contains(s, $"fn_get_available_copies({s.BookId})", "book_copies_id", s.CopyId),
        ["fn_get_copy_by_barcode"]    = s => Contains(s, $"fn_get_copy_by_barcode('{s.Barcode}')", "book_copies_id", s.CopyId),

        // search
        ["fn_search_authors"] = s => Contains(s, $"fn_search_authors('{s.Tag}')", "author_id", s.AuthorId),
        ["fn_search_books"]   = s => Contains(s, $"fn_search_books('{s.Tag}')", "book_id", s.BookId),
        ["fn_search_dewey"]   = s => Contains(s, $"fn_search_dewey('{s.Tag}')", "dewey_id", s.DeweyId),

        // writes: ADD is exercised by the seed, UPDATE here
        ["sp_action_author"] = s => Update(s,
            $"CALL sp_action_author(0, {s.AuthorId}, 'New', NULL, 'Name', '1900-01-01', '1980-05-05', 'n', 'UPDATE')",
            $"SELECT count(*) FROM tblauthor WHERE author_id = {s.AuthorId} AND first_name = 'New' AND death_date = '1980-05-05'"),
        ["sp_action_book_status"] = s => Update(s,
            $"CALL sp_action_book_status(0, {s.BookStatusId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblbook_status WHERE book_status_id = {s.BookStatusId} AND book_status = 'changed'"),
        ["sp_action_book_type"] = s => Update(s,
            $"CALL sp_action_book_type(0, {s.BookTypeId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblbook_type WHERE book_type_id = {s.BookTypeId} AND book_type = 'changed'"),
        ["sp_action_colour_code"] = s => Update(s,
            $"CALL sp_action_colour_code(0, {s.ColourCodeId}, 'changed', 9, 'UPDATE')",
            $"SELECT count(*) FROM tblcolour_code WHERE colour_code_id = {s.ColourCodeId} AND rotational_order = 9"),
        ["sp_action_dewey_class"] = s => Update(s,
            $"CALL sp_action_dewey_class(0, {s.DeweyId}, '999', 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tbldewey_class WHERE dewey_id = {s.DeweyId} AND dewey_caption = 'changed'"),
        ["sp_action_genre"] = s => Update(s,
            $"CALL sp_action_genre(0, {s.GenreId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblgenre_form WHERE genre_form_id = {s.GenreId} AND genre_form_name = 'changed'"),
        ["sp_action_language"] = s => Update(s,
            $"CALL sp_action_language(0, {s.LanguageId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tbllanguage WHERE language_id = {s.LanguageId} AND language = 'changed'"),
        ["sp_action_loan_status"] = s => Update(s,
            $"CALL sp_action_loan_status(0, {s.LoanStatusId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblloan_status WHERE loan_status_id = {s.LoanStatusId} AND loan_status = 'changed'"),
        ["sp_action_member_status"] = s => Update(s,
            $"CALL sp_action_member_status(0, {s.MemberStatusId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblmember_status WHERE member_status_id = {s.MemberStatusId} AND status = 'changed'"),
        ["sp_action_publisher"] = s => Update(s,
            $"CALL sp_action_publisher(0, {s.PublisherId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblpublisher WHERE publisher_id = {s.PublisherId} AND publisher_name = 'changed'"),
        ["sp_action_shelf_type"] = s => Update(s,
            $"CALL sp_action_shelf_type(0, {s.ShelfTypeId}, 'changed', 'UPDATE')",
            $"SELECT count(*) FROM tblshelf_type WHERE shelf_type_id = {s.ShelfTypeId} AND shelf_type = 'changed'"),
        ["sp_action_student_batch"] = s => Update(s,
            $"CALL sp_action_student_batch(0, {s.BatchId}, 'changed', 2030, {s.ColourCodeId}, 7, 'UPDATE')",
            $"SELECT count(*) FROM tblstudent_batch WHERE student_batch_id = {s.BatchId} AND school_year = 2030"),
        ["sp_action_book"] = async s =>
        {
            await Update(s,
                $"CALL sp_action_book(0, {s.BookId}, 'changed', NULL, NULL, 1, {s.LanguageId}, {s.BookTypeId}, {s.DeweyId}, {s.PublisherId}, NULL, NULL, NULL, NULL, NULL, NULL, 'UPDATE')",
                $"SELECT count(*) FROM tblbook WHERE book_id = {s.BookId} AND title = 'changed' AND cover_image_url = '/c.jpg'");
            await Update(s,
                $"CALL sp_action_book(0, {s.BookId}, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 'DELETE')",
                $"SELECT count(*) FROM tblbook WHERE book_id = {s.BookId} AND NOT is_active");
            (await Count(s, $"SELECT count(*) FROM fn_get_book({s.BookId})")).Should().Be(0);
            (await Count(s, $"SELECT count(*) FROM fn_get_books_list() WHERE id = {s.BookId}")).Should().Be(0);
            (await Count(s, $"SELECT count(*) FROM fn_search_books('changed') WHERE book_id = {s.BookId}")).Should().Be(0);
        },
        ["sp_action_book_copy"] = async s =>
        {
            // The status change and the other details are stored; book and barcode stay.
            await s.ActionAsync("CALL sp_action_book_status(0, 0, @v, 'ADD')", new { v = s.Tag + "-shelved" });
            var other = await s.Db.ExecuteScalarAsync<long>(
                "SELECT book_status_id FROM tblbook_status WHERE book_status = @v", new { v = s.Tag + "-shelved" });
            var issued = await s.Db.ExecuteScalarAsync<long>(
                "SELECT book_status_id FROM tblbook_status WHERE lower(book_status) = 'issued' LIMIT 1");

            string Change(long id, string barcode, long status) =>
                $"CALL sp_action_book_copy(0, {id}, {s.BookId}, {barcode}, {status}, {s.ShelfTypeId}, 'B2', '2025-01-01', 99.50, 'Fair', 'n', 'UPDATE')";
            string Add(string book, string barcode, long status) =>
                $"CALL sp_action_book_copy(0, 0, {book}, {barcode}, {status}, NULL, NULL, NULL, NULL, 'Good', NULL, 'ADD')";
            var delete = $"CALL sp_action_book_copy(0, {s.CopyId}, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 'DELETE')";

            await Update(s, Change(s.CopyId, "NULL", other),
                $"SELECT count(*) FROM tblbook_copies WHERE book_copies_id = {s.CopyId} AND book_status_id = {other} " +
                $"AND shelf_location = 'B2' AND purchase_price = 99.50 AND barcode_id = '{s.Barcode}'");

            // Barcodes are stored trimmed, and the new ID is returned.
            var (added, newId) = await s.Db.QuerySingleAsync<(int, long)>(
                Add($"{s.BookId}", $"'  {s.Barcode}-n  '", s.BookStatusId));
            added.Should().Be(1);
            (await Count(s, $"SELECT count(*) FROM tblbook_copies WHERE book_copies_id = {newId} AND barcode_id = '{s.Barcode}-n'"))
                .Should().Be(1);

            string[] rejected =
            [
                // duplicate, padded duplicate, blank, unknown book, Issued, unknown status
                Add($"{s.BookId}", $"'{s.Barcode}'", s.BookStatusId),
                Add($"{s.BookId}", $"' {s.Barcode} '", s.BookStatusId),
                Add($"{s.BookId}", "'   '", s.BookStatusId),
                Add("-1", $"'{s.Barcode}-x'", s.BookStatusId),
                Add($"{s.BookId}", $"'{s.Barcode}-x'", issued),
                Add($"{s.BookId}", $"'{s.Barcode}-x'", -1),
                // changed barcode, hand-set Issued, unknown status, unknown copy, unknown action
                Change(s.CopyId, $"'{s.Barcode}-2'", other),
                Change(s.CopyId, "NULL", issued),
                Change(s.CopyId, "NULL", -1),
                Change(-1, "NULL", other),
                $"CALL sp_action_book_copy(0, {s.CopyId}, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 'OTHER')",
            ];
            foreach (var call in rejected)
                (await s.Db.ExecuteScalarAsync<int>(call)).Should().Be(99, call);

            // While a loan is open the status is fixed and the copy stays.
            await s.Db.ExecuteAsync(
                "INSERT INTO tblloan (due_date, book_copies_id, entrance_id) VALUES (now(), @copy, @member)",
                new { copy = s.CopyId, member = s.MemberId });
            (await s.Db.ExecuteScalarAsync<int>(Change(s.CopyId, "NULL", s.BookStatusId))).Should().Be(99);
            (await s.Db.ExecuteScalarAsync<int>(delete)).Should().Be(99);
            await s.ActionAsync(Change(s.CopyId, "NULL", other), new { });
            await s.Db.ExecuteAsync("UPDATE tblloan SET return_date = now() WHERE book_copies_id = @copy", new { copy = s.CopyId });

            await Update(s, delete,
                $"SELECT count(*) FROM tblbook_copies WHERE book_copies_id = {s.CopyId} AND NOT is_active");
            (await s.Db.ExecuteScalarAsync<int>(delete)).Should().Be(99);
            (await s.Db.ExecuteScalarAsync<int>(Add($"{s.BookId}", $"'{s.Barcode}'", s.BookStatusId)))
                .Should().Be(99, "a withdrawn copy keeps its barcode");
            (await Count(s, $"SELECT count(*) FROM fn_get_book_copies({s.BookId}) WHERE book_copies_id = {s.CopyId}"))
                .Should().Be(0);
            (await Count(s, $"SELECT total_copies FROM fn_get_book({s.BookId})")).Should().Be(1);
            (await Count(s, "SELECT count(*) FROM tblerror_log WHERE procedure = 'sp_action_book_copy' " +
                "AND error !~ '^SQLSTATE [0-9A-Z]{5}$'")).Should().Be(0);
        },
        ["sp_action_book_author"] = async s =>
        {
            await s.ActionAsync($"CALL sp_action_book_author(0, {s.BookId}, {s.AuthorId}, 'Author', 'DELETE')", new { });
            (await Count(s, $"SELECT count(*) FROM fn_get_book_authors({s.BookId})")).Should().Be(0);
        },
        ["sp_action_book_genre"] = async s =>
        {
            await s.ActionAsync($"CALL sp_action_book_genre(0, {s.BookId}, {s.GenreId}, 'DELETE')", new { });
            (await Count(s, $"SELECT count(*) FROM fn_get_book_genres({s.BookId})")).Should().Be(0);
        },
        ["sp_sync_book_authors"] = async s =>
        {
            await s.Db.ExecuteAsync("CALL sp_sync_book_authors(@book, @ids)", new { book = s.BookId, ids = new[] { s.AuthorId } });
            (await Count(s, $"SELECT count(*) FROM fn_get_book_authors({s.BookId})")).Should().Be(1);
        },
        ["sp_sync_book_genres"] = async s =>
        {
            await s.Db.ExecuteAsync("CALL sp_sync_book_genres(@book, @ids)", new { book = s.BookId, ids = Array.Empty<long>() });
            (await Count(s, $"SELECT count(*) FROM fn_get_book_genres({s.BookId})")).Should().Be(0);
        },

        // members
        ["fn_get_all_members"] = async s =>
        {
            await Contains(s, "fn_get_all_members()", "entrance_id", s.MemberId);
            (await Count(s, $"SELECT count(*) FROM fn_get_all_members() WHERE entrance_id = {s.MemberId} " +
                "AND max_books_allowed = 4 AND NOT face_vector_stored")).Should().Be(1);
        },
        ["fn_get_member"] = async s =>
        {
            (await Count(s, $"SELECT count(*) FROM fn_get_member({s.MemberId}) WHERE student_batch_id = {s.BatchId} " +
                "AND max_books_allowed = 4 AND date_of_birth = '2010-05-04' AND NOT face_vector_stored")).Should().Be(1);
            (await Count(s, "SELECT count(*) FROM fn_get_member(-1)")).Should().Be(0);
        },
        ["fn_search_members"] = async s =>
        {
            await Contains(s, $"fn_search_members('{s.Tag.ToUpperInvariant()}')", "entrance_id", s.MemberId);
            await Contains(s, $"fn_search_members('{s.Tag} Member')", "entrance_id", s.MemberId);
            await Contains(s, "fn_search_members('0771234567')", "entrance_id", s.MemberId);
            await Contains(s, $"fn_search_members('{s.MemberId}')", "entrance_id", s.MemberId);
            // Wildcards are plain characters.
            (await Count(s, $"SELECT count(*) FROM fn_search_members('%{s.Tag}')")).Should().Be(0);
        },
        ["sp_action_member"] = async s =>
        {
            await s.ActionAsync("CALL sp_action_member_status(0, 0, @v, 'ADD')", new { v = s.Tag + "-left" });
            var left = await s.Db.ExecuteScalarAsync<long>(
                "SELECT member_status_id FROM tblmember_status WHERE status = @v", new { v = s.Tag + "-left" });

            await Update(s,
                $"CALL sp_action_member(0, {s.MemberId}, 'New', 'M', 'Name', NULL, NULL, NULL, NULL, NULL, NULL, {left}, NULL, NULL, NULL, 'n', 'UPDATE')",
                $"SELECT count(*) FROM tblmember WHERE entrance_id = {s.MemberId} AND first_name = 'New' " +
                $"AND member_status_id = {left} AND student_batch_id IS NULL");

            const string rest = "NULL, NULL, NULL, NULL, NULL, NULL";
            string[] rejected =
            [
                // unknown member, unknown status, unknown batch, missing name, missing status, unknown action
                $"CALL sp_action_member(0, -1, 'A', NULL, 'B', {rest}, {left}, NULL, NULL, NULL, NULL, 'UPDATE')",
                $"CALL sp_action_member(0, 0, 'A', NULL, 'B', {rest}, -1, NULL, NULL, NULL, NULL, 'ADD')",
                $"CALL sp_action_member(0, 0, 'A', NULL, 'B', {rest}, {left}, -1, NULL, NULL, NULL, 'ADD')",
                $"CALL sp_action_member(0, 0, ' ', NULL, 'B', {rest}, {left}, NULL, NULL, NULL, NULL, 'ADD')",
                $"CALL sp_action_member(0, 0, 'A', NULL, 'B', {rest}, NULL, NULL, NULL, NULL, NULL, 'ADD')",
                $"CALL sp_action_member(0, {s.MemberId}, 'A', NULL, 'B', {rest}, {left}, NULL, NULL, NULL, NULL, 'DELETE')",
            ];
            foreach (var call in rejected)
                (await s.Db.ExecuteScalarAsync<int>(call)).Should().Be(99, call);

            (await Count(s, $"SELECT count(*) FROM tblmember WHERE entrance_id = {s.MemberId}")).Should().Be(1);
            (await Count(s, "SELECT count(*) FROM tblerror_log WHERE procedure = 'sp_action_member' " +
                "AND error !~ '^SQLSTATE [0-9A-Z]{5}$'")).Should().Be(0);
        },

        // loan settings and closed days
        ["fn_get_loan_settings"] = async s =>
            (await Count(s, "SELECT count(*) FROM fn_get_loan_settings()")).Should().Be(1),
        ["sp_action_loan_setting"] = async s =>
        {
            await Update(s,
                "CALL sp_action_loan_setting(0, 21, 5, 12.50, 0, 'UPDATE')",
                "SELECT count(*) FROM fn_get_loan_settings() WHERE loan_period_days = 21 AND max_books = 5 " +
                "AND fine_rate_per_day = 12.50 AND max_renewals = 0");

            string[] rejected =
            [
                "CALL sp_action_loan_setting(0, 0, 5, 1, 1, 'UPDATE')",
                "CALL sp_action_loan_setting(0, 14, 0, 1, 1, 'UPDATE')",
                "CALL sp_action_loan_setting(0, 14, 3, -1, 1, 'UPDATE')",
                "CALL sp_action_loan_setting(0, 14, 3, 1, 11, 'UPDATE')",
                "CALL sp_action_loan_setting(0, NULL, 3, 1, 1, 'UPDATE')",
                "CALL sp_action_loan_setting(0, 14, 3, 50, 2, 'ADD')",
            ];
            foreach (var call in rejected)
                (await s.Db.ExecuteScalarAsync<int>(call)).Should().Be(99, call);

            (await Count(s, "SELECT count(*) FROM tblloan_setting WHERE loan_period_days = 21")).Should().Be(1);
        },
        ["fn_get_closed_days"] = async s =>
        {
            var id = await AddClosedDay(s, "'2090-01-01', 'r', false, NULL");
            await Contains(s, "fn_get_closed_days()", "close_day_id", id);
        },
        ["fn_get_closed_day"] = async s =>
        {
            var id = await AddClosedDay(s, "'2090-01-01', 'r', false, NULL");
            await Contains(s, $"fn_get_closed_day({id})", "close_day_id", id);
            (await Count(s, "SELECT count(*) FROM fn_get_closed_day(-1)")).Should().Be(0);
        },
        ["fn_is_closed_day"] = async s =>
        {
            await s.Db.ExecuteAsync("UPDATE tblclose_day SET is_active = false");
            await AddClosedDay(s, "'2090-03-15', NULL, false, NULL");
            var sunday = await AddClosedDay(s, "NULL, NULL, true, 0");

            (await Count(s, "SELECT fn_is_closed_day('2090-03-15')::int")).Should().Be(1);
            (await Count(s, "SELECT fn_is_closed_day('2090-03-16')::int")).Should().Be(0);
            // 2090-03-12 and 2026-12-27 are Sundays.
            (await Count(s, "SELECT fn_is_closed_day('2090-03-12')::int")).Should().Be(1);
            (await Count(s, "SELECT fn_is_closed_day('2026-12-27')::int")).Should().Be(1);

            await s.ActionAsync($"CALL sp_action_closed_day(0, {sunday}, NULL, NULL, NULL, NULL, 'DELETE')", new { });
            (await Count(s, "SELECT fn_is_closed_day('2026-12-27')::int")).Should().Be(0);
        },
        ["sp_action_closed_day"] = async s =>
        {
            await s.Db.ExecuteAsync("UPDATE tblclose_day SET is_active = false");
            var dated = await AddClosedDay(s, "'2090-05-01', 'Labour Day', false, 3");
            var weekly = await AddClosedDay(s, "'2090-05-02', 'Weekend', true, 0");
            // Only the column that belongs to the kind of day is stored.
            (await Count(s, $"SELECT count(*) FROM tblclose_day WHERE close_day_id = {dated} AND recurrence_day IS NULL")).Should().Be(1);
            (await Count(s, $"SELECT count(*) FROM tblclose_day WHERE close_day_id = {weekly} AND close_date IS NULL")).Should().Be(1);

            await Update(s,
                $"CALL sp_action_closed_day(0, {dated}, '2090-05-03', 'Moved', false, NULL, 'UPDATE')",
                $"SELECT count(*) FROM tblclose_day WHERE close_day_id = {dated} AND close_date = '2090-05-03' AND reason = 'Moved'");

            foreach (var day in Enumerable.Range(1, 5))
                await AddClosedDay(s, $"NULL, NULL, true, {day}");

            string[] rejected =
            [
                // duplicate date, duplicate weekday, seventh weekday, nothing chosen, bad weekday, unknown id, unknown action
                "CALL sp_action_closed_day(0, 0, '2090-05-03', NULL, false, NULL, 'ADD')",
                "CALL sp_action_closed_day(0, 0, NULL, NULL, true, 0, 'ADD')",
                "CALL sp_action_closed_day(0, 0, NULL, NULL, true, 6, 'ADD')",
                $"CALL sp_action_closed_day(0, {dated}, NULL, NULL, true, 6, 'UPDATE')",
                "CALL sp_action_closed_day(0, 0, NULL, NULL, false, NULL, 'ADD')",
                "CALL sp_action_closed_day(0, 0, NULL, NULL, true, 7, 'ADD')",
                "CALL sp_action_closed_day(0, -1, '2090-06-01', NULL, false, NULL, 'UPDATE')",
                "CALL sp_action_closed_day(0, -1, NULL, NULL, NULL, NULL, 'DELETE')",
                "CALL sp_action_closed_day(0, 0, '2090-06-01', NULL, false, NULL, 'OTHER')",
            ];
            foreach (var call in rejected)
                (await s.Db.ExecuteScalarAsync<int>(call)).Should().Be(99, call);

            await Update(s,
                $"CALL sp_action_closed_day(0, {dated}, NULL, NULL, NULL, NULL, 'DELETE')",
                $"SELECT count(*) FROM tblclose_day WHERE close_day_id = {dated} AND NOT is_active");
            (await Count(s, $"SELECT count(*) FROM fn_get_closed_days() WHERE close_day_id = {dated}")).Should().Be(0);
            // A removed date can be added again.
            await AddClosedDay(s, "'2090-05-03', NULL, false, NULL");
        },

        // loans (their rules are covered in LoanRoutineTests)
        ["fn_loan_due_date"] = async s =>
        {
            await s.Db.ExecuteAsync("UPDATE tblclose_day SET is_active = false");
            (await Count(s, "SELECT (fn_loan_due_date('2090-03-01', 2) = '2090-03-03')::int")).Should().Be(1);
            (await Count(s, "SELECT (fn_loan_due_date('2090-03-01', 0) IS NULL)::int")).Should().Be(1);
        },
        ["fn_open_days_between"] = async s =>
        {
            await s.Db.ExecuteAsync("UPDATE tblclose_day SET is_active = false");
            (await Count(s, "SELECT fn_open_days_between('2090-03-01', '2090-03-04')")).Should().Be(3);
            (await Count(s, "SELECT fn_open_days_between('2090-03-04', '2090-03-01')")).Should().Be(0);
        },
        ["fn_get_new_due_date"] = async s =>
            (await Count(s, "SELECT count(*) FROM fn_get_new_due_date('2090-03-01') WHERE due_date > '2090-03-01'"))
                .Should().Be(1),
        ["fn_get_borrower"] = async s =>
        {
            await Contains(s, $"fn_get_borrower({s.MemberId})", "entrance_id", s.MemberId);
            (await Count(s, "SELECT count(*) FROM fn_get_borrower(-1)")).Should().Be(0);
        },
        ["fn_get_loans"] = async s =>
        {
            var loan = await IssueLoan(s);
            await Contains(s, "fn_get_loans('2026-03-05', NULL, false)", "loan_id", loan);
            await Contains(s, $"fn_get_loans('2090-01-01', {loan}, true)", "loan_id", loan);
        },
        ["fn_get_loans_page"] = async s =>
        {
            var loan = await IssueLoan(s);
            await Contains(s, $"fn_get_loans_page('2026-03-05', NULL, '{s.Barcode}', 1, 10)", "loan_id", loan);
        },
        ["fn_get_loan_summary"] = async s =>
        {
            await IssueLoan(s);
            (await Count(s, "SELECT total_loans FROM fn_get_loan_summary('2026-03-05')")).Should().BeGreaterThan(0);
        },
        ["sp_action_loan"] = async s =>
        {
            var loan = await IssueLoan(s);
            await Update(s,
                $"CALL sp_action_loan(0, {loan}, NULL, NULL, NULL, '2026-03-06', NULL, 'RETURN')",
                $"SELECT count(*) FROM tblloan WHERE loan_id = {loan} AND return_date IS NOT NULL");
            (await s.Db.ExecuteScalarAsync<int>(
                $"CALL sp_action_loan(0, {loan}, NULL, NULL, NULL, '2026-03-06', NULL, 'OTHER')")).Should().Be(99);
        },

        // fines (0007); the late return raises the fine through the trigger
        ["trg_fn_loan_fine"] = async s => await LateReturn(s),
        ["fn_raise_fine"] = async s =>
        {
            var loan = await LateReturn(s);
            await s.Db.ExecuteAsync("DELETE FROM tblfine WHERE loan_id = @loan", new { loan });
            await s.Db.ExecuteAsync($"SELECT fn_raise_fine({loan})");
            (await Count(s, $"SELECT count(*) FROM tblfine WHERE loan_id = {loan}")).Should().Be(1);
        },
        ["fn_get_fines"] = async s =>
        {
            var loan = await LateReturn(s);
            await Contains(s, $"fn_get_fines(NULL, {loan})", "loan_id", loan);
        },
        ["sp_action_fine"] = async s =>
        {
            var loan = await LateReturn(s);
            var fine = await s.Db.ExecuteScalarAsync<long>("SELECT fine_id FROM tblfine WHERE loan_id = @loan", new { loan });
            await Update(s,
                $"CALL sp_action_fine(0, NULL, {fine}, '2026-05-02', NULL, NULL, 'PAY')",
                $"SELECT count(*) FROM tblfine WHERE fine_id = {fine} AND receipt_number IS NOT NULL");
        },

        // sign-in (0009); lockout and token rules are covered in AuthRoutineTests
        ["sp_action_librarian"] = async s => await AddLibrarian(s),
        ["fn_get_librarian"] = async s =>
        {
            var id = await AddLibrarian(s);
            await Contains(s, $"fn_get_librarian({id})", "librarian_id", id);
        },
        ["sp_begin_login"] = async s =>
        {
            var id = await AddLibrarian(s);
            (await s.Db.ExecuteScalarAsync<int>(
                "CALL sp_begin_login(0, NULL, NULL, @email, '2026-03-05')", new { email = Email(s) })).Should().Be(1);
            (await Count(s, $"SELECT failed_attempts FROM tbllibrarian WHERE librarian_id = {id}")).Should().Be(1);
        },
        ["sp_complete_login"] = async s =>
        {
            var id = await AddLibrarian(s);
            await Update(s,
                $"CALL sp_complete_login(0, {id}, '2026-03-05')",
                $"SELECT count(*) FROM tbllibrarian WHERE librarian_id = {id} AND last_login = '2026-03-05'");
        },
        ["sp_action_refresh_token"] = async s =>
        {
            var id = await AddLibrarian(s);
            await Update(s,
                $"CALL sp_action_refresh_token(0, {id}, NULL, '{s.Tag}', '2026-03-05', '2026-03-12', 'ISSUE')",
                $"SELECT count(*) FROM tblrefresh_token WHERE librarian_id = {id}");
        },
        ["fn_current_librarian"] = async s =>
        {
            var id = await AddLibrarian(s);
            await s.Db.ExecuteAsync("SELECT set_config('xlib.librarian_id', @id, true)", new { id = id.ToString() });
            (await Count(s, "SELECT fn_current_librarian()")).Should().Be(id);
        },
        ["trg_fn_record_librarian"] = async s =>
        {
            var id = await AddLibrarian(s);
            await s.Db.ExecuteAsync("SELECT set_config('xlib.librarian_id', @id, true)", new { id = id.ToString() });
            var loan = await IssueLoan(s);
            (await Count(s, $"SELECT issued_by FROM tblloan WHERE loan_id = {loan}")).Should().Be(id);
        },

        // support routines
        ["generate_id"] = async s =>
            (await Count(s, "SELECT generate_id('seq_book')")).Should().BeGreaterThan(2_000_000_000_000_000),
        // Values are checked in ReportRoutineTests.
        ["fn_get_library_summary"] = async s =>
            (await Count(s, "SELECT total_books FROM fn_get_library_summary('2026-03-05')")).Should().BePositive(),
        ["fn_get_monthly_activity"] = async s =>
            (await Count(s, "SELECT count(*) FROM fn_get_monthly_activity('2026-03-05', 6)")).Should().Be(6),
        ["fn_get_books_by_type"] = async s =>
            (await Count(s, $"SELECT book_count FROM fn_get_books_by_type() WHERE book_type = '{s.Tag}'")).Should().Be(1),
        ["fn_get_top_books"] = async s =>
            (await Count(s, "SELECT count(*) FROM fn_get_top_books('2150-01-01', '2150-02-01', 5)")).Should().Be(0),
        ["fn_get_dashboard_loans"] = async s =>
            (await Count(s, "SELECT count(*) FROM fn_get_dashboard_loans('2026-03-05', false, 0)")).Should().Be(0),
        ["fn_update_member_timestamp"] = async s =>
        {
            var id = await s.Db.ExecuteScalarAsync<long>(
                "INSERT INTO tblmember (first_name, last_name, member_status_id, student_batch_id, updated_at) " +
                "VALUES ('A', 'B', @status, @batch, '2000-01-01') RETURNING entrance_id",
                new { status = s.MemberStatusId, batch = s.BatchId });
            await s.Db.ExecuteAsync("UPDATE tblmember SET notes = 'x' WHERE entrance_id = @id", new { id });
            (await Count(s, $"SELECT count(*) FROM tblmember WHERE entrance_id = {id} AND updated_at > '2001-01-01'"))
                .Should().Be(1);
        },
    };

    public static IEnumerable<object[]> RoutineNames => Cases.Keys.Select(name => new object[] { name });

    [Theory]
    [MemberData(nameof(RoutineNames))]
    public async Task Routine_Works(string name)
    {
        await using var connection = await database.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var seed = await RoutineSeed.CreateAsync(connection);
        await Cases[name](seed);

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task EveryRoutineInTheSchema_HasExactlyOneTestCase()
    {
        await using var connection = await database.OpenAsync();
        var routines = await connection.QueryAsync<string>(
            "SELECT p.proname::text FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace " +
            "WHERE n.nspname = 'public' AND NOT EXISTS " +
            "(SELECT 1 FROM pg_depend d WHERE d.objid = p.oid AND d.deptype = 'e')");

        // A second overload of a routine would show up here as a duplicate.
        routines.Should().BeEquivalentTo(Cases.Keys);
    }

    [Fact]
    public async Task WriteRoutine_WithUnknownAction_Returns99()
    {
        await using var connection = await database.OpenAsync();
        var result = await connection.ExecuteScalarAsync<int>("CALL sp_action_language(0, 0, 'x', 'DELETE')");
        result.Should().Be(99);
    }

    [Fact]
    public async Task ClosedDayWrites_HoldOneLockUntilTheTransactionEnds()
    {
        const string tryLock = "SELECT pg_try_advisory_xact_lock(hashtext('sp_action_closed_day'))";
        await using var writer = await database.OpenAsync();
        await using var other = await database.OpenAsync();
        await using var transaction = await writer.BeginTransactionAsync();

        // A refused call is enough: the lock is taken before any check.
        await writer.ExecuteScalarAsync<int>("CALL sp_action_closed_day(0, -1, NULL, NULL, NULL, NULL, 'DELETE')");

        (await other.ExecuteScalarAsync<bool>(tryLock)).Should().BeFalse();
        await transaction.RollbackAsync();
        (await other.ExecuteScalarAsync<bool>(tryLock)).Should().BeTrue();
    }

    private static Task<long> Count(RoutineSeed seed, string sql) => seed.Db.ExecuteScalarAsync<long>(sql);

    private static string Email(RoutineSeed seed) => $"{seed.Tag}@staff.test";

    private static async Task<long> AddLibrarian(RoutineSeed seed)
    {
        await seed.ActionAsync(
            "CALL sp_action_librarian(0, 'Test', 'Staff', @email, 'not-a-hash', 'Librarian', true, 'ADD')",
            new { email = Email(seed) });
        return await seed.Db.ExecuteScalarAsync<long>(
            "SELECT librarian_id FROM tbllibrarian WHERE email = @email", new { email = Email(seed) });
    }

    /// <summary>Lends the seeded copy to the seeded member on 2026-03-05. Returns the loan.</summary>
    private static async Task<long> IssueLoan(RoutineSeed seed)
    {
        await seed.Db.ExecuteAsync(
            "UPDATE tblmember SET member_status_id = (SELECT min(member_status_id) FROM tblmember_status WHERE status = 'Active') " +
            "WHERE entrance_id = @id", new { id = seed.MemberId });
        await seed.Db.ExecuteAsync("UPDATE tblclose_day SET is_active = false");
        var call = $"CALL sp_action_loan(0, 0, NULL, {seed.MemberId}, '{seed.Barcode}', '2026-03-05', NULL, 'ISSUE')";
        var (result, id, reason) = await seed.Db.QuerySingleAsync<(int, long?, string?)>(call);
        result.Should().Be(1, reason);
        return id!.Value;
    }

    /// <summary>A loan returned long after its due date, so that it has a fine. Returns the loan ID.</summary>
    private static async Task<long> LateReturn(RoutineSeed seed)
    {
        var loan = await IssueLoan(seed);
        await seed.Db.ExecuteAsync("UPDATE tblloan_setting SET fine_rate_per_day = 50");
        await seed.ActionAsync($"CALL sp_action_loan(0, {loan}, NULL, NULL, NULL, '2026-05-01', NULL, 'RETURN')", new { });
        (await Count(seed, $"SELECT count(*) FROM tblfine WHERE loan_id = {loan}")).Should().Be(1);
        return loan;
    }

    /// <summary>Arguments are date, reason, is_recurring and recurrence_day. Returns the new ID.</summary>
    private static async Task<long> AddClosedDay(RoutineSeed seed, string arguments)
    {
        var call = $"CALL sp_action_closed_day(0, 0, {arguments}, 'ADD')";
        var (result, id) = await seed.Db.QuerySingleAsync<(int, long)>(call);
        result.Should().Be(1, call);
        return id;
    }

    private static async Task Contains(RoutineSeed seed, string call, string idColumn, long id)
        => (await Count(seed, $"SELECT count(*) FROM {call} WHERE {idColumn} = {id}"))
            .Should().BeGreaterThan(0, call);

    private static async Task Update(RoutineSeed seed, string call, string check)
    {
        await seed.ActionAsync(call, new { });
        (await Count(seed, check)).Should().Be(1, call);
    }
}
