using Dapper;
using FluentAssertions;
using XlibraryPro.Domain.Models.Reports;
using XlibraryPro.Infrastructure.Persistence.Repositories;
using Scene = XlibraryPro.Tests.Database.LoanRoutineTests.Scene;

namespace XlibraryPro.Tests.Database;

/// <summary>
/// Read functions of migration 0008. The database keeps rows from other tests, so figures are
/// compared before and after, or looked up by this test's own rows.
/// </summary>
[Collection(DatabaseCollection.Name)]
public class ReportRoutineTests(TestDatabase database)
{
    // A month no other test writes to, so its loans and fines are this test's plus earlier runs'.
    private static readonly DateTime Then = new(2091, 7, 10, 9, 0, 0);
    private static readonly DateOnly ThenDay = DateOnly.FromDateTime(Then);

    private ReportRepository Repo => new(database);

    [Fact]
    public async Task Summary_AndMonths_CountALateReturnAndItsFine()
    {
        // Committed, so that the repository's own connection sees the rows; the loan is removed afterwards.
        await using var scene = await Scene.CreateAsync(database, commit: true, period: 1);
        var rate = await scene.Db.QuerySingleAsync<decimal>("SELECT fine_rate_per_day FROM tblloan_setting");
        // The setting is shared by all tests, so it is put back even when an assertion fails.
        try
        {
            await scene.Db.ExecuteAsync("UPDATE tblloan_setting SET fine_rate_per_day = 20");
            await LateReturnAsync(scene);
        }
        finally
        {
            await scene.Db.ExecuteAsync("UPDATE tblloan_setting SET fine_rate_per_day = @rate", new { rate });
        }
    }

    private async Task LateReturnAsync(Scene scene)
    {
        var later = ThenDay.AddDays(20);
        var before = await Repo.GetSummaryAsync(later);
        var dueDay = ThenDay.AddDays(1);
        var overdueOnDueDay = (await Repo.GetSummaryAsync(dueDay)).OverdueLoans;
        var overdueDayAfter = (await Repo.GetSummaryAsync(dueDay.AddDays(1))).OverdueLoans;
        var monthBefore = await MonthAsync(later, 7);

        var loan = await scene.IssueAsync(now: Then);
        var open = await Repo.GetSummaryAsync(later);

        open.ActiveLoans.Should().Be(before.ActiveLoans + 1);
        open.IssuedCopies.Should().Be(before.IssuedCopies + 1);
        open.OverdueLoans.Should().Be(before.OverdueLoans + 1);
        open.LoansThisMonth.Should().Be(before.LoansThisMonth + 1);
        // A loan is not overdue on its due date, only from the next day.
        (await scene.DueDateAsync(loan.Id)).Should().Be(dueDay);
        (await Repo.GetSummaryAsync(dueDay)).OverdueLoans.Should().Be(overdueOnDueDay);
        (await Repo.GetSummaryAsync(dueDay.AddDays(1))).OverdueLoans.Should().Be(overdueDayAfter + 1);

        (await scene.ReturnAsync(loan.Id, now: Then.AddDays(10))).VOut.Should().Be(1);
        var fine =await scene.Db.QuerySingleAsync<decimal>(
            "SELECT fine_amount FROM tblfine WHERE loan_id = @id", new { id = loan.Id });
        var returned = await Repo.GetSummaryAsync(later);

        returned.ActiveLoans.Should().Be(before.ActiveLoans);
        returned.PendingFineCount.Should().Be(before.PendingFineCount + 1);
        returned.PendingFineAmount.Should().Be(before.PendingFineAmount + fine);
        var month = await MonthAsync(later, 7);
        month.Should().BeEquivalentTo(new
        {
            Loans = monthBefore.Loans + 1, Returns = monthBefore.Returns + 1,
            FinesPending = monthBefore.FinesPending + fine, monthBefore.FinesCollected,
        });

        await scene.Db.ExecuteAsync(
            "UPDATE tblfine SET waived = true, waived_date = @at, reason = 'test' WHERE loan_id = @id",
            new { id = loan.Id, at = Then.AddDays(10) });
        var waived = await Repo.GetSummaryAsync(later);

        waived.PendingFineCount.Should().Be(before.PendingFineCount);
        waived.PendingFineAmount.Should().Be(before.PendingFineAmount);
        waived.FinesCollectedThisMonth.Should().Be(before.FinesCollectedThisMonth);
        (await MonthAsync(later, 7)).FinesPending.Should().Be(monthBefore.FinesPending);

        await scene.Db.ExecuteAsync(
            "UPDATE tblfine SET waived = false, amount_paid = fine_amount, payment_date = @at WHERE loan_id = @id",
            new { id = loan.Id, at = Then.AddDays(11) });
        var paid = await Repo.GetSummaryAsync(later);

        paid.PendingFineCount.Should().Be(before.PendingFineCount);
        paid.FinesCollectedThisMonth.Should().Be(before.FinesCollectedThisMonth + fine);
        (await MonthAsync(later, 7)).FinesCollected.Should().Be(monthBefore.FinesCollected + fine);
        // Seen from the next month, the same money and loans are "last month".
        var next = await Repo.GetSummaryAsync(new DateOnly(2091, 8, 1));
        next.LoansLastMonth.Should().Be(paid.LoansThisMonth);
        next.FinesCollectedLastMonth.Should().Be(paid.FinesCollectedThisMonth);
    }

    [Fact]
    public async Task Summary_LeavesOutRemovedBooksAndCopiesAndInactiveMembers()
    {
        var before = await Repo.GetSummaryAsync(ThenDay);

        await using var scene = await Scene.CreateAsync(database, commit: true);
        (await scene.IssueAsync(now: Then)).VOut.Should().Be(1);
        var added = await Repo.GetSummaryAsync(ThenDay);

        added.TotalBooks.Should().Be(before.TotalBooks + 1);
        added.TotalCopies.Should().Be(before.TotalCopies + 1);
        added.IssuedCopies.Should().Be(before.IssuedCopies + 1);
        added.TotalMembers.Should().Be(before.TotalMembers + 1);
        added.ActiveMembers.Should().Be(before.ActiveMembers + 1);

        var ids = new { copy = scene.Seed.CopyId, book = scene.Seed.BookId, member = scene.Seed.MemberId };
        await scene.Db.ExecuteAsync("UPDATE tblbook_copies SET is_active = false WHERE book_copies_id = @copy", ids);
        var noCopy = await Repo.GetSummaryAsync(ThenDay);

        noCopy.TotalBooks.Should().Be(before.TotalBooks + 1);
        noCopy.TotalCopies.Should().Be(before.TotalCopies);
        noCopy.IssuedCopies.Should().Be(before.IssuedCopies);

        await scene.Db.ExecuteAsync("UPDATE tblbook_copies SET is_active = true WHERE book_copies_id = @copy", ids);
        await scene.Db.ExecuteAsync("UPDATE tblbook SET is_active = false WHERE book_id = @book", ids);
        var noBook = await Repo.GetSummaryAsync(ThenDay);

        noBook.TotalBooks.Should().Be(before.TotalBooks);
        noBook.TotalCopies.Should().Be(before.TotalCopies);
        noBook.IssuedCopies.Should().Be(before.IssuedCopies);

        // NULL when there is no other status, which is not active either.
        await scene.Db.ExecuteAsync(
            "UPDATE tblmember SET member_status_id = (SELECT min(member_status_id) FROM tblmember_status " +
            "WHERE lower(status) <> 'active') WHERE entrance_id = @member", ids);
        var inactive = await Repo.GetSummaryAsync(ThenDay);

        inactive.TotalMembers.Should().Be(before.TotalMembers + 1);
        inactive.ActiveMembers.Should().Be(before.ActiveMembers);
    }

    [Fact]
    public async Task Months_RunFromTheFirstInstantToTheLast()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true, maxBooks: 4);
        var rate = await scene.Db.QuerySingleAsync<decimal>("SELECT fine_rate_per_day FROM tblloan_setting");
        // One microsecond is the smallest step the database keeps.
        var may = new DateTime(2093, 5, 1);
        var june = may.AddMonths(1);
        DateTime[] instants = [may.AddTicks(-10), may, june.AddTicks(-10), june];
        var inMay = new DateOnly(2093, 5, 15);
        var inJune = new DateOnly(2093, 6, 15);
        var before = await Repo.GetSummaryAsync(inMay);
        var monthsBefore = (await Repo.GetMonthlyActivityAsync(inJune, 3)).ToList();

        var loans = new List<long>();
        for (var i = 0; i < instants.Length; i++)
        {
            var barcode = i == 0 ? scene.Seed.Barcode : await scene.AddCopyAsync($"m{i}");
            var issued = await scene.IssueAsync(barcode, now: instants[i]);
            issued.VOut.Should().Be(1, issued.Reason);
            loans.Add(issued.Id);
        }
        var ids = new { ids = loans.ToArray() };

        // Each loan is returned at the instant it was issued, long after a due date moved into the past.
        try
        {
            await scene.Db.ExecuteAsync("UPDATE tblloan_setting SET fine_rate_per_day = 20");
            await scene.Db.ExecuteAsync("UPDATE tblloan SET due_date = '2093-03-01' WHERE loan_id = ANY(@ids)", ids);
            await scene.Db.ExecuteAsync("UPDATE tblloan SET return_date = issue_date WHERE loan_id = ANY(@ids)", ids);
        }
        finally
        {
            await scene.Db.ExecuteAsync("UPDATE tblloan_setting SET fine_rate_per_day = @rate", new { rate });
        }

        var fines = new List<decimal>();
        foreach (var id in loans)
            fines.Add(await scene.Db.QuerySingleAsync<decimal>(
                "SELECT fine_amount FROM tblfine WHERE loan_id = @id", new { id }));
        var unpaid = (await Repo.GetMonthlyActivityAsync(inJune, 3)).ToList();

        await scene.Db.ExecuteAsync(
            "UPDATE tblfine f SET amount_paid = f.fine_amount, payment_date = l.return_date " +
            "FROM tblloan l WHERE l.loan_id = f.loan_id AND f.loan_id = ANY(@ids)", ids);
        var paid = (await Repo.GetMonthlyActivityAsync(inJune, 3)).ToList();
        var after = await Repo.GetSummaryAsync(inMay);

        // April, May, June.
        unpaid.Zip(monthsBefore, (now, then) => now.Loans - then.Loans).Should().Equal(1, 2, 1);
        unpaid.Zip(monthsBefore, (now, then) => now.Returns - then.Returns).Should().Equal(1, 2, 1);
        unpaid.Zip(monthsBefore, (now, then) => now.FinesPending - then.FinesPending)
            .Should().Equal(fines[0], fines[1] + fines[2], fines[3]);
        paid.Zip(monthsBefore, (now, then) => now.FinesCollected - then.FinesCollected)
            .Should().Equal(fines[0], fines[1] + fines[2], fines[3]);

        after.LoansThisMonth.Should().Be(before.LoansThisMonth + 2);
        after.LoansLastMonth.Should().Be(before.LoansLastMonth + 1);
        after.FinesCollectedThisMonth.Should().Be(before.FinesCollectedThisMonth + fines[1] + fines[2]);
        after.FinesCollectedLastMonth.Should().Be(before.FinesCollectedLastMonth + fines[0]);
    }

    [Fact]
    public async Task Months_AreSixInOrder_WithEmptyOnesAsZero()
    {
        var months = (await Repo.GetMonthlyActivityAsync(new DateOnly(2150, 2, 14), 6)).ToList();

        months.Select(m => m.MonthStart).Should().Equal(
            new DateOnly(2149, 9, 1), new DateOnly(2149, 10, 1), new DateOnly(2149, 11, 1),
            new DateOnly(2149, 12, 1), new DateOnly(2150, 1, 1), new DateOnly(2150, 2, 1));
        months.Should().OnlyContain(m => m.Loans == 0 && m.Returns == 0 && m.FinesCollected == 0 && m.FinesPending == 0);
    }

    [Fact]
    public async Task BooksByType_CountsActiveTitles()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true);

        (await Repo.GetBooksByTypeAsync()).Should().ContainSingle(t => t.BookType == scene.Seed.Tag)
            .Which.BookCount.Should().Be(1);

        await scene.Db.ExecuteAsync("UPDATE tblbook SET is_active = false WHERE book_id = @id", new { id = scene.Seed.BookId });
        (await Repo.GetBooksByTypeAsync()).Should().NotContain(t => t.BookType == scene.Seed.Tag);
    }

    [Fact]
    public async Task TopBooks_CountLoansInThePeriodOnly()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true);
        var loan = await scene.IssueAsync(now: Then);

        var top = await Repo.GetTopBooksAsync(ThenDay.AddDays(-1), ThenDay, 1000);

        top.Should().ContainSingle(b => b.BookId == scene.Seed.BookId).Which.LoanCount.Should().Be(1);
        (await Repo.GetTopBooksAsync(ThenDay.AddDays(1), ThenDay.AddDays(2), 1000))
            .Should().NotContain(b => b.BookId == scene.Seed.BookId);
        (await Repo.GetTopBooksAsync(ThenDay.AddDays(-9), ThenDay.AddDays(-1), 1000))
            .Should().NotContain(b => b.BookId == scene.Seed.BookId);
        (await Repo.GetTopBooksAsync(ThenDay, ThenDay, 1)).Should().HaveCount(1);
        loan.Id.Should().BePositive();
    }

    [Fact]
    public async Task DashboardLoans_GiveTheStatusAndOpenDaysOverdue()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true, period: 1);
        var loan = await scene.IssueAsync(now: Then);
        var due = DateOnly.FromDateTime(await scene.Db.QuerySingleAsync<DateTime>(
            "SELECT due_date FROM tblloan WHERE loan_id = @id", new { id = loan.Id }));

        var onTime = await FindAsync(due, false, loan.Id);
        onTime.Should().BeEquivalentTo(new { LoanStatus = "Active", DaysOverdue = 0, DueDate = due, BookTitle = scene.Seed.Tag });
        onTime!.MemberName.Should().Be($"{scene.Seed.Tag} Member");
        (await FindAsync(due, true, loan.Id)).Should().BeNull();

        var late = await FindAsync(due.AddDays(7), true, loan.Id);
        late!.LoanStatus.Should().Be("Overdue");
        late.DaysOverdue.Should().Be(await scene.Db.QuerySingleAsync<int>(
            "SELECT fn_open_days_between(@due, @to)", new { due, to = due.AddDays(7) }));

        await scene.ReturnAsync(loan.Id, now: Then.AddDays(9));
        (await FindAsync(due.AddDays(30), false, loan.Id))!.LoanStatus.Should().Be("Returned");
        (await FindAsync(due.AddDays(30), true, loan.Id)).Should().BeNull();
        (await Repo.GetDashboardLoansAsync(due, false, 2)).Count().Should().BeLessThanOrEqualTo(2);
    }

    private async Task<MonthlyActivityModel> MonthAsync(DateOnly today, int month)
        => (await Repo.GetMonthlyActivityAsync(today, 6)).Single(m => m.MonthStart.Month == month);

    private async Task<DashboardLoanModel?> FindAsync(DateOnly today, bool overdueOnly, long loanId)
        => (await Repo.GetDashboardLoansAsync(today, overdueOnly, int.MaxValue))
            .SingleOrDefault(l => l.LoanId == loanId);
}
