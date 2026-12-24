using Dapper;
using FluentAssertions;
using Npgsql;
using XlibraryPro.Domain.Models.Loans;
using XlibraryPro.Infrastructure.Persistence.Repositories;

namespace XlibraryPro.Tests.Database;

/// <summary>Loan rules of migration 0006.</summary>
[Collection(DatabaseCollection.Name)]
public class LoanRoutineTests(TestDatabase database)
{
    // A Thursday.
    internal static readonly DateTime Now = new(2026, 3, 5, 10, 30, 0);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    [Fact]
    public async Task DueDate_CountsOpenDaysOnly()
    {
        await using var scene = await Scene.CreateAsync(database, period: 3);
        await scene.CloseWeekdayAsync(6);
        await scene.CloseWeekdayAsync(0);
        await scene.CloseDateAsync(new DateOnly(2026, 3, 9));

        var loan = await scene.IssueAsync();

        // Friday 6, then Tuesday 10 and Wednesday 11: the weekend and Monday 9 do not count.
        loan.VOut.Should().Be(1, loan.Reason);
        (await scene.DueDateAsync(loan.Id)).Should().Be(new DateOnly(2026, 3, 11));
        (await scene.Db.QuerySingleAsync<DateOnly>("SELECT due_date FROM fn_get_new_due_date(@today)", new { today = Today }))
            .Should().Be(new DateOnly(2026, 3, 11));
    }

    [Fact]
    public async Task DueDate_StopsWhenNoDayIsOpen()
    {
        await using var scene = await Scene.CreateAsync(database);
        for (var day = 0; day <= 6; day++)
            await scene.CloseWeekdayAsync(day);

        (await scene.IssueAsync()).Should().BeEquivalentTo(new { VOut = 99, Reason = "NO_DUE_DATE" });
    }

    [Fact]
    public async Task IssueAndReturn_MoveTheCopyBetweenIssuedAndAvailable()
    {
        await using var scene = await Scene.CreateAsync(database);

        var issued = await scene.IssueAsync(notes: "  spine torn ");
        issued.VOut.Should().Be(1, issued.Reason);
        (await scene.CopyStatusAsync()).Should().Be("Issued");
        (await scene.Db.QuerySingleAsync<string>(
            "SELECT s.loan_status || '/' || l.notes FROM tblloan l JOIN tblloan_status s USING (loan_status_id) WHERE l.loan_id = @id",
            new { id = issued.Id })).Should().Be("Active/spine torn");
        (await scene.IssueAsync()).Reason.Should().Be("ON_LOAN");

        var returned = await scene.ReturnAsync(barcode: $" {scene.Seed.Barcode} ");
        returned.Should().BeEquivalentTo(new { VOut = 1, issued.Id });
        (await scene.CopyStatusAsync()).Should().Be("Available");
        (await scene.Db.QuerySingleAsync<string>(
            "SELECT s.loan_status || '/' || l.return_date::date FROM tblloan l JOIN tblloan_status s USING (loan_status_id) WHERE l.loan_id = @id",
            new { id = issued.Id })).Should().Be("Returned/2026-03-05");

        (await scene.ReturnAsync(issued.Id)).Reason.Should().Be("ALREADY_RETURNED");
        (await scene.ReturnAsync(barcode: scene.Seed.Barcode)).Reason.Should().Be("NOT_ON_LOAN");
        (await scene.ReturnAsync(barcode: "no-such-copy")).Reason.Should().Be("NO_COPY");
        (await scene.ReturnAsync(1)).Reason.Should().Be("NO_LOAN");

        // A returned copy can go out again.
        (await scene.IssueAsync()).VOut.Should().Be(1);
    }

    [Theory]
    [InlineData("UPDATE tblmember SET member_status_id = NULL WHERE entrance_id = @member", "MEMBER_NOT_ACTIVE")]
    [InlineData("UPDATE tblbook_copies SET is_active = false WHERE book_copies_id = @copy", "COPY_REMOVED")]
    [InlineData("UPDATE tblbook SET is_active = false WHERE book_id = @book", "BOOK_REMOVED")]
    [InlineData("UPDATE tblbook_copies SET book_status_id = (SELECT min(book_status_id) FROM tblbook_status WHERE book_status = 'Damaged') WHERE book_copies_id = @copy", "NOT_AVAILABLE")]
    [InlineData("UPDATE tblbook_copies SET barcode_id = barcode_id || '-x' WHERE book_copies_id = @copy", "NO_COPY")]
    public async Task Issue_IsRefused(string change, string reason)
    {
        await using var scene = await Scene.CreateAsync(database);
        await scene.Db.ExecuteAsync(change,
            new { member = scene.Seed.MemberId, copy = scene.Seed.CopyId, book = scene.Seed.BookId });

        var result = await scene.IssueAsync();

        result.Should().BeEquivalentTo(new { VOut = 99, Reason = reason });
        (await scene.Db.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM tblloan WHERE entrance_id = @id", new { id = scene.Seed.MemberId })).Should().Be(0);
    }

    [Fact]
    public async Task Issue_ToAnUnknownMemberIsRefused()
    {
        await using var scene = await Scene.CreateAsync(database);

        (await scene.IssueAsync(member: 1)).Reason.Should().Be("NO_MEMBER");
    }

    [Fact]
    public async Task BookLimit_IsTheBatchLimit_AndTheGlobalOneWithoutABatch()
    {
        await using var scene = await Scene.CreateAsync(database, maxBooks: 1);
        var second = await scene.AddCopyAsync("two");
        var third = await scene.AddCopyAsync("three");
        await scene.Db.ExecuteAsync("UPDATE tblstudent_batch SET max_books_allowed = 2 WHERE student_batch_id = @id",
            new { id = scene.Seed.BatchId });

        (await scene.IssueAsync()).VOut.Should().Be(1);
        (await scene.IssueAsync(second)).VOut.Should().Be(1);
        (await scene.IssueAsync(third)).Reason.Should().Be("LIMIT");

        await scene.Db.ExecuteAsync("UPDATE tblmember SET student_batch_id = NULL WHERE entrance_id = @id",
            new { id = scene.Seed.MemberId });
        await scene.ReturnAsync(barcode: second);
        (await scene.IssueAsync(third)).Reason.Should().Be("LIMIT");
        (await scene.Db.QuerySingleAsync<int>("SELECT max_books FROM fn_get_borrower(@id)", new { id = scene.Seed.MemberId }))
            .Should().Be(1);
    }

    [Fact]
    public async Task Renew_MovesTheDateLogsItAndStopsAtTheMaximum()
    {
        await using var scene = await Scene.CreateAsync(database, period: 7, maxRenewals: 1);
        var loan = await scene.IssueAsync();

        // On the day of issue the date would not move, so nothing is used up.
        (await scene.RenewAsync(loan.Id)).Reason.Should().Be("NOT_LATER");

        var renewed = await scene.RenewAsync(loan.Id, Now.AddDays(3));
        renewed.VOut.Should().Be(1, renewed.Reason);
        (await scene.DueDateAsync(loan.Id)).Should().Be(Today.AddDays(10));
        (await scene.Db.QuerySingleAsync<string>(
            "SELECT old_due_date::date || ' ' || new_due_date::date FROM tblrenewal WHERE loan_id = @id", new { id = loan.Id }))
            .Should().Be("2026-03-12 2026-03-15");

        (await scene.RenewAsync(loan.Id, Now.AddDays(5))).Reason.Should().Be("NO_RENEWALS");
        await scene.ReturnAsync(loan.Id);
        (await scene.RenewAsync(loan.Id, Now.AddDays(5))).Reason.Should().Be("ALREADY_RETURNED");
    }

    [Fact]
    public async Task Renew_NeverShortensALoan_AndRefusesAnOverdueOne()
    {
        await using var scene = await Scene.CreateAsync(database, period: 14);
        var loan = await scene.IssueAsync();
        await scene.Db.ExecuteAsync("UPDATE tblloan_setting SET loan_period_days = 1");

        (await scene.RenewAsync(loan.Id, Now.AddDays(2))).Reason.Should().Be("NOT_LATER");
        (await scene.RenewAsync(loan.Id, Now.AddDays(15))).Reason.Should().Be("OVERDUE");
        (await scene.DueDateAsync(loan.Id)).Should().Be(Today.AddDays(14));
    }

    [Fact]
    public async Task Renew_IsRefusedForAMemberWhoIsNotActive()
    {
        await using var scene = await Scene.CreateAsync(database, period: 7);
        var loan = await scene.IssueAsync();
        await scene.Db.ExecuteAsync("UPDATE tblmember SET member_status_id = NULL WHERE entrance_id = @id",
            new { id = scene.Seed.MemberId });

        // Three days later the date would otherwise move.
        (await scene.RenewAsync(loan.Id, Now.AddDays(3))).Reason.Should().Be("MEMBER_NOT_ACTIVE");

        (await scene.DueDateAsync(loan.Id)).Should().Be(Today.AddDays(7));
        (await scene.Db.ExecuteScalarAsync<int>("SELECT renewal_count FROM tblloan WHERE loan_id = @id", new { id = loan.Id }))
            .Should().Be(0);
    }

    [Fact]
    public async Task Overdue_StartsTheDayAfterTheDueDate_AndCountsOpenDays()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var loan = await scene.IssueAsync();
        var due = Today.AddDays(1);

        Task<IEnumerable<LoanModel>> Read(DateOnly today, bool overdueOnly) => scene.Db.QueryAsync<LoanModel>(
            "SELECT * FROM fn_get_loans(@today, @id, @overdueOnly)", new { today, id = loan.Id, overdueOnly });

        (await Read(due, true)).Should().BeEmpty();
        (await Read(due.AddDays(3), true)).Single().Should().BeEquivalentTo(
            new { IsOverdue = true, DaysOverdue = 3, MemberPhone = "0771234567", LoanStatus = "Active" });
        // The phone number is for the overdue list only.
        (await Read(due.AddDays(3), false)).Single().MemberPhone.Should().BeNull();

        await scene.CloseDateAsync(due.AddDays(2));
        (await Read(due.AddDays(3), true)).Single().DaysOverdue.Should().Be(2);

        await scene.ReturnAsync(loan.Id);
        (await Read(due.AddDays(3), true)).Should().BeEmpty();
    }

    [Fact]
    public async Task Page_FiltersByStatusAndSearch_AndPagesWithTheTotal()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1, maxBooks: 9);
        await scene.Db.ExecuteAsync("UPDATE tblstudent_batch SET max_books_allowed = 9 WHERE student_batch_id = @id",
            new { id = scene.Seed.BatchId });
        var late = await scene.IssueAsync();
        var second = await scene.AddCopyAsync("two");
        var third = await scene.AddCopyAsync("three");
        var current = await scene.IssueAsync(second, now: Now.AddDays(5));
        var returned = await scene.IssueAsync(third);
        await scene.ReturnAsync(returned.Id);
        var today = Today.AddDays(5);
        var term = scene.Seed.Barcode.ToUpperInvariant();

        async Task<(long Total, long[] Ids)> Page(string? status, string? search, int page = 1, int size = 10)
        {
            var rows = (await scene.Db.QueryAsync<LoanPageRow>(
                "SELECT * FROM fn_get_loans_page(@today, @status, @search, @page, @size)",
                new { today, status, search, page, size })).ToList();
            return (rows.FirstOrDefault()?.TotalCount ?? 0, rows.Select(r => r.LoanId).ToArray());
        }

        // Open loans by due date, then returned ones.
        (await Page(null, term)).Ids.Should().Equal(late.Id, current.Id, returned.Id);
        (await Page("overdue", term)).Ids.Should().Equal(late.Id);
        (await Page("active", term)).Ids.Should().Equal(current.Id);
        (await Page("returned", term)).Ids.Should().Equal(returned.Id);
        (await Page(null, term, page: 2, size: 2)).Should().BeEquivalentTo((Total: 3L, Ids: new[] { returned.Id }));
        // A page past the end gives the last one.
        (await Page(null, term, page: 9, size: 2)).Ids.Should().Equal(returned.Id);
        // The title and the member's name are searched too, and wildcards are plain text.
        (await Page(null, scene.Seed.Tag)).Total.Should().Be(3);
        (await Page(null, $"{scene.Seed.Tag} member")).Total.Should().Be(3);
        (await Page(null, $"{scene.Seed.Barcode}%")).Total.Should().Be(0);
        (await Page(null, "no such loan " + scene.Seed.Tag)).Total.Should().Be(0);
    }

    [Fact]
    public async Task Summary_CountsEveryLoan()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1, maxBooks: 9);
        await scene.Db.ExecuteAsync("UPDATE tblstudent_batch SET max_books_allowed = 9 WHERE student_batch_id = @id",
            new { id = scene.Seed.BatchId });
        var second = await scene.AddCopyAsync("two");
        var third = await scene.AddCopyAsync("three");
        var repo = () => scene.Db.QuerySingleAsync<LoanSummaryModel>(
            "SELECT * FROM fn_get_loan_summary(@today)", new { today = Today.AddDays(1000) });
        var before = await repo();

        // One long overdue, one not yet due, one returned.
        (await scene.IssueAsync()).VOut.Should().Be(1);
        (await scene.IssueAsync(second, now: Now.AddDays(1000))).VOut.Should().Be(1);
        var returned = await scene.IssueAsync(third);
        (await scene.ReturnAsync(returned.Id)).VOut.Should().Be(1);
        var after = await repo();

        after.TotalLoans.Should().Be(before.TotalLoans + 3);
        after.ActiveLoans.Should().Be(before.ActiveLoans + 1);
        after.ReturnedLoans.Should().Be(before.ReturnedLoans + 1);
        after.OverdueLoans.Should().Be(before.OverdueLoans + 1);
        after.OverdueMembers.Should().Be(before.OverdueMembers + 1);
        after.OverdueDays.Should().Be(before.OverdueDays + 999);
        after.MaxDaysOverdue.Should().BeGreaterThanOrEqualTo(999);
        (after.ActiveLoans + after.OverdueLoans + after.ReturnedLoans).Should().Be(after.TotalLoans);
    }

    [Fact]
    public async Task Migration_CanRunAgain_AndTheIndexStopsASecondOpenLoan()
    {
        await using var scene = await Scene.CreateAsync(database);
        var script = await MigrationBodyAsync("0006_loans.sql");
        await scene.Db.ExecuteAsync(script);
        await scene.Db.ExecuteAsync(script);

        (await scene.Db.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM tblloan_status WHERE lower(loan_status) IN ('active', 'returned')")).Should().Be(2);

        await scene.IssueAsync();
        var second = () => scene.Db.ExecuteAsync(
            "INSERT INTO tblloan (due_date, book_copies_id, entrance_id) VALUES (now(), @copy, @member)",
            new { copy = scene.Seed.CopyId, member = scene.Seed.MemberId });
        (await second.Should().ThrowAsync<PostgresException>()).Which.ConstraintName.Should().Be("uq_loan_open_copy");
    }

    [Fact]
    public async Task Repository_MatchesTheRoutines()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true);
        var repo = new LoanRepository(database);

        var issued = await repo.ActionAsync(
            new LoanWriteModel(0, scene.Seed.MemberId, scene.Seed.Barcode, Now, "note"), "ISSUE");
        issued.Should().Match<LoanActionOutcome>(o => o.VOut == 1 && o.LoanId > 0 && o.Reason == null);

        var due = (await repo.GetByIdAsync(issued.LoanId, Today))!.DueDate;
        due.Should().BeAfter(Today);
        var listed = await repo.GetPageAsync(Today, null, scene.Seed.Barcode, 1, 10);
        listed.Total.Should().Be(1);
        listed.Items.Should().ContainSingle(l => l.LoanId == issued.LoanId && l.IssueDate == Today);
        (await repo.GetPageAsync(due.AddDays(30), "overdue", scene.Seed.Barcode, 1, 10))
            .Items.Should().ContainSingle(l => l.LoanId == issued.LoanId && l.MemberPhone != null);
        (await repo.GetSummaryAsync(due.AddDays(30))).OverdueLoans.Should().BePositive();
        (await repo.GetBorrowerAsync(scene.Seed.MemberId))!.OpenLoans.Should().Be(1);
        (await repo.GetNewDueDateAsync(Today))!.DueDate.Should().NotBeNull();

        (await repo.ActionAsync(new LoanWriteModel(issued.LoanId, null, null, Now.AddDays(3), null), "RENEW"))
            .VOut.Should().Be(1);
        (await repo.ActionAsync(new LoanWriteModel(0, null, scene.Seed.Barcode, Now, null), "RETURN"))
            .Should().Be(new LoanActionOutcome(1, issued.LoanId, null));
        (await repo.ActionAsync(new LoanWriteModel(issued.LoanId, null, null, Now, null), "RETURN"))
            .Reason.Should().Be("ALREADY_RETURNED");
    }

    [Fact]
    public async Task TwoIssuesOfOneCopy_OnlyOneSucceeds()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true);
        var other = await scene.AddMemberAsync();

        var second = await RaceAsync(
            scene, (scene.Seed.MemberId, scene.Seed.Barcode), (other, scene.Seed.Barcode));

        second.Should().BeEquivalentTo(new { VOut = 99, Reason = "ON_LOAN" });
    }

    [Fact]
    public async Task TwoIssuesToOneMember_CannotPassTheLimit()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true);
        var second = await scene.AddCopyAsync("two");
        await scene.Db.ExecuteAsync("UPDATE tblstudent_batch SET max_books_allowed = 1 WHERE student_batch_id = @id",
            new { id = scene.Seed.BatchId });

        var result = await RaceAsync(
            scene, (scene.Seed.MemberId, scene.Seed.Barcode), (scene.Seed.MemberId, second));

        result.Should().BeEquivalentTo(new { VOut = 99, Reason = "LIMIT" });
    }

    /// <summary>Issues the first loan in an open transaction, so that the second has to wait for it.</summary>
    private async Task<LoanActionOutcome> RaceAsync(
        Scene scene, (long Member, string Barcode) first, (long Member, string Barcode) second)
    {
        Task<LoanActionOutcome> waiting;
        await using (var transaction = await scene.Db.BeginTransactionAsync())
        {
            var winner = await scene.IssueAsync(first.Barcode, first.Member);
            winner.VOut.Should().Be(1, winner.Reason);

            waiting = Task.Run(() => new LoanRepository(database).ActionAsync(
                new LoanWriteModel(0, second.Member, second.Barcode, Now, null), "ISSUE"));
            (await Task.WhenAny(waiting, Task.Delay(1000))).Should().NotBe(waiting, "the rows are locked");

            await transaction.CommitAsync();
        }
        return await waiting.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>The migration without its own BEGIN and COMMIT, so that it can be rolled back.</summary>
    internal static async Task<string> MigrationBodyAsync(string name)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "db", "migrations", name)))
            folder = folder.Parent;

        folder.Should().NotBeNull("the migrations are part of the repository");
        var lines = await File.ReadAllLinesAsync(Path.Combine(folder!.FullName, "db", "migrations", name));
        return string.Join('\n', lines.Where(line => line is not ("BEGIN;" or "COMMIT;")));
    }

    private sealed class Outcome
    {
        public int VOut { get; set; }
        public long? PId { get; set; }
        public string? PReason { get; set; }
    }

    internal sealed record Result(int VOut, long Id, string? Reason);

    /// <summary>
    /// A seeded member and copy with known loan rules and no closed days. Unless committed,
    /// everything is rolled back; a committed scene puts the shared rules back itself.
    /// </summary>
    internal sealed class Scene : IAsyncDisposable
    {
        public required NpgsqlConnection Db { get; init; }
        public required RoutineSeed Seed { get; init; }
        private NpgsqlTransaction? _transaction;
        private bool _committed;
        private (int Period, int Books, int Renewals) _rules;
        private long[] _closedDays = [];

        public static async Task<Scene> CreateAsync(
            TestDatabase database, bool commit = false, int period = 14, int maxBooks = 3, int maxRenewals = 2)
        {
            var db = await database.OpenAsync();
            var transaction = commit ? null : await db.BeginTransactionAsync();
            var seed = await RoutineSeed.CreateAsync(db);
            var scene = new Scene { Db = db, Seed = seed, _transaction = transaction, _committed = commit };

            await db.ExecuteAsync(
                "UPDATE tblmember SET member_status_id = (SELECT min(member_status_id) FROM tblmember_status WHERE status = 'Active') " +
                "WHERE entrance_id = @id", new { id = seed.MemberId });
            scene._rules = await db.QuerySingleAsync<(int, int, int)>(
                "SELECT loan_period_days, max_books, max_renewals FROM tblloan_setting");
            scene._closedDays = (await db.QueryAsync<long>(
                "UPDATE tblclose_day SET is_active = false WHERE is_active RETURNING close_day_id")).ToArray();
            await scene.SetRulesAsync(period, maxBooks, maxRenewals);
            return scene;
        }

        private Task SetRulesAsync(int period, int maxBooks, int maxRenewals) => Db.ExecuteAsync(
            "UPDATE tblloan_setting SET loan_period_days = @period, max_books = @maxBooks, max_renewals = @maxRenewals",
            new { period, maxBooks, maxRenewals });

        public Task CloseWeekdayAsync(int day) => Db.ExecuteAsync(
            "INSERT INTO tblclose_day (close_day_id, is_recurring, recurrence_day) VALUES (generate_id('seq_close_day'), true, @day)",
            new { day });

        public Task CloseDateAsync(DateOnly date) => Db.ExecuteAsync(
            "INSERT INTO tblclose_day (close_day_id, close_date, is_recurring) VALUES (generate_id('seq_close_day'), @date, false)",
            new { date });

        public async Task<string> AddCopyAsync(string suffix)
        {
            var barcode = $"{Seed.Barcode}-{suffix}";
            await Seed.ActionAsync(
                "CALL sp_action_book_copy(0, 0, @book, @barcode, @status, NULL, NULL, NULL, NULL, 'Good', NULL, 'ADD')",
                new { book = Seed.BookId, barcode, status = Seed.BookStatusId });
            return barcode;
        }

        public Task<long> AddMemberAsync() => Db.ExecuteScalarAsync<long>(
            "INSERT INTO tblmember (entrance_id, first_name, last_name, member_status_id) " +
            "SELECT generate_id('seq_member'), @tag, 'Second', member_status_id FROM tblmember WHERE entrance_id = @id " +
            "RETURNING entrance_id", new { tag = Seed.Tag, id = Seed.MemberId });

        public Task<Result> IssueAsync(string? barcode = null, long? member = null, string? notes = null, DateTime? now = null)
            => CallAsync("ISSUE", 0, member ?? Seed.MemberId, barcode ?? Seed.Barcode, now ?? Now, notes);

        public Task<Result> ReturnAsync(long id = 0, string? barcode = null, DateTime? now = null)
            => CallAsync("RETURN", id, null, barcode, now ?? Now, null);

        public Task<Result> RenewAsync(long id, DateTime? now = null)
            => CallAsync("RENEW", id, null, null, now ?? Now, null);

        public Task<DateOnly> DueDateAsync(long loanId) => Db.QuerySingleAsync<DateOnly>(
            "SELECT due_date FROM tblloan WHERE loan_id = @loanId", new { loanId });

        public Task<string> CopyStatusAsync() => Db.QuerySingleAsync<string>(
            "SELECT book_status FROM fn_get_copy_by_barcode(@barcode)", new { barcode = Seed.Barcode });

        private async Task<Result> CallAsync(
            string action, long id, long? member, string? barcode, DateTime now, string? notes)
        {
            var row = await Db.QuerySingleAsync<Outcome>(
                "CALL sp_action_loan(0, @id, NULL, @member, @barcode, @now, @notes, @action)",
                new { id, member, barcode, now, notes, action });
            return new Result(row.VOut, row.PId ?? 0, row.PReason);
        }

        public async ValueTask DisposeAsync()
        {
            if (_transaction is not null)
                await _transaction.DisposeAsync();
            // Committed loans are removed so that they do not build up as overdue rows.
            if (_committed)
            {
                await Db.ExecuteAsync(
                    "DELETE FROM tblfine f USING tblloan l, tblbook_copies c WHERE l.loan_id = f.loan_id " +
                    "AND c.book_copies_id = l.book_copies_id AND c.book_id = @id", new { id = Seed.BookId });
                await Db.ExecuteAsync(
                    "DELETE FROM tblloan l USING tblbook_copies c WHERE c.book_copies_id = l.book_copies_id AND c.book_id = @id",
                    new { id = Seed.BookId });
                await SetRulesAsync(_rules.Period, _rules.Books, _rules.Renewals);
                await Db.ExecuteAsync("UPDATE tblclose_day SET is_active = true WHERE close_day_id = ANY(@ids)",
                    new { ids = _closedDays });
            }
            await Db.DisposeAsync();
        }
    }
}
