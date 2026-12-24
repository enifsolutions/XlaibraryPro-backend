using Dapper;
using FluentAssertions;
using Npgsql;
using XlibraryPro.Domain.Models.Fines;
using XlibraryPro.Domain.Models.Loans;
using XlibraryPro.Infrastructure.Persistence.Repositories;
using Scene = XlibraryPro.Tests.Database.LoanRoutineTests.Scene;

namespace XlibraryPro.Tests.Database;

/// <summary>Fine rules of migration 0007.</summary>
[Collection(DatabaseCollection.Name)]
public class FineRoutineTests(TestDatabase database)
{
    // A Thursday. A one-day loan is due on Friday 6 March.
    private static readonly DateTime Now = LoanRoutineTests.Now;
    private static readonly DateOnly Due = new(2026, 3, 6);

    [Fact]
    public async Task LateReturn_IsFinedForOpenDaysAtTheConfiguredRate()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        await SetRateAsync(scene, 12.5m);
        var loan = await scene.IssueAsync();
        await scene.CloseWeekdayAsync(0);
        await scene.CloseDateAsync(new DateOnly(2026, 3, 9));

        // Saturday 7, Tuesday 10 and Wednesday 11: Sunday 8 and Monday 9 are closed.
        (await scene.ReturnAsync(loan.Id, now: Now.AddDays(6))).VOut.Should().Be(1);

        var fine = (await FinesAsync(scene, loan.Id)).Single();
        fine.Should().BeEquivalentTo(new
        {
            LoanId = loan.Id, EntranceId = scene.Seed.MemberId, DaysOverdue = 3, RatePerDay = 12.5m,
            FineAmount = 37.5m, AmountPaid = 0m, FineStatus = "Pending", DueDate = Due,
            ReturnDate = new DateOnly(2026, 3, 11), ReceiptNumber = (long?)null,
        });

        // A later change of the rate or the closed days does not change the fine.
        await SetRateAsync(scene, 100);
        await scene.Db.ExecuteAsync("UPDATE tblclose_day SET is_active = false");
        (await FinesAsync(scene, loan.Id)).Single().FineAmount.Should().Be(37.5m);
    }

    [Theory]
    [InlineData(1, false, 50)]  // returned on the due date
    [InlineData(2, true, 50)]   // a day late, but the library was closed
    [InlineData(5, false, 0)]   // late, but fines are switched off
    public async Task NothingToCharge_MakesNoFine(int returnedAfterDays, bool closeSaturday, int rate)
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        await SetRateAsync(scene, rate);
        var loan = await scene.IssueAsync();
        if (closeSaturday)
            await scene.CloseWeekdayAsync(6);

        (await scene.ReturnAsync(loan.Id, now: Now.AddDays(returnedAfterDays))).VOut.Should().Be(1);

        (await FinesAsync(scene, loan.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task ReturnByBarcode_AlsoRaisesTheFine()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var loan = await scene.IssueAsync();

        await scene.ReturnAsync(barcode: scene.Seed.Barcode, now: Now.AddDays(3));

        (await FinesAsync(scene, loan.Id)).Single().Should().BeEquivalentTo(new { DaysOverdue = 2 });
    }

    [Fact]
    public async Task Pay_TakesTheWholeAmountOnce_AndGivesAReceipt()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var fine = await LateReturnAsync(scene);

        (await CallAsync(scene.Db, "PAY", fine.FineId, notes: " cash ")).Should().Be(new FineActionOutcome(1, null));

        var paid = (await FinesAsync(scene, fine.LoanId)).Single();
        paid.Should().BeEquivalentTo(new
        {
            FineStatus = "Paid", AmountPaid = fine.FineAmount, Notes = "cash",
            PaymentDate = new DateOnly(2026, 3, 9),
        });
        paid.ReceiptNumber.Should().BePositive();

        (await CallAsync(scene.Db, "PAY", fine.FineId)).Reason.Should().Be("ALREADY_PAID");
        (await CallAsync(scene.Db, "WAIVE", fine.FineId, "too late")).Reason.Should().Be("ALREADY_PAID");
        (await FinesAsync(scene, fine.LoanId)).Single().Should().BeEquivalentTo(paid);
    }

    [Fact]
    public async Task ReceiptNumbers_GoUp()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var first = await LateReturnAsync(scene);
        await CallAsync(scene.Db, "PAY", first.FineId);
        var second = await LateReturnAsync(scene);
        await CallAsync(scene.Db, "PAY", second.FineId);

        var numbers = new[] { first, second }.Select(async f => (await FinesAsync(scene, f.LoanId)).Single().ReceiptNumber!.Value);
        var receipts = new[] { await numbers.First(), await numbers.Last() };

        receipts[1].Should().BeGreaterThan(receipts[0]);
    }

    [Fact]
    public async Task Waive_NeedsAReason_AndEndsTheFine()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var fine = await LateReturnAsync(scene);

        (await CallAsync(scene.Db, "WAIVE", fine.FineId, "   ")).Reason.Should().Be("NO_REASON");
        (await CallAsync(scene.Db, "WAIVE", fine.FineId, " first offence ")).VOut.Should().Be(1);

        (await FinesAsync(scene, fine.LoanId)).Single().Should().BeEquivalentTo(new
        {
            FineStatus = "Waived", WaiveReason = "first offence", WaivedDate = new DateOnly(2026, 3, 9),
            AmountPaid = 0m, ReceiptNumber = (long?)null, PaymentDate = (DateOnly?)null,
        });
        (await CallAsync(scene.Db, "PAY", fine.FineId)).Reason.Should().Be("WAIVED");
        (await CallAsync(scene.Db, "WAIVE", fine.FineId, "again")).Reason.Should().Be("WAIVED");
        (await CallAsync(scene.Db, "PAY", 1)).Reason.Should().Be("NO_FINE");
        (await CallAsync(scene.Db, "REFUND", fine.FineId)).Reason.Should().Be("BAD_REQUEST");
    }

    [Fact]
    public async Task Database_RefusesASecondFineForALoan_AndARepeatedReceipt()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var first = await LateReturnAsync(scene);
        var second = await LateReturnAsync(scene);
        await CallAsync(scene.Db, "PAY", first.FineId);

        async Task RefusedAsync(string sql, string constraint)
        {
            await scene.Db.ExecuteAsync("SAVEPOINT attempt");
            var act = () => scene.Db.ExecuteAsync(sql, new { first = first.FineId, second = second.FineId });
            (await act.Should().ThrowAsync<PostgresException>()).Which.ConstraintName.Should().Be(constraint);
            await scene.Db.ExecuteAsync("ROLLBACK TO SAVEPOINT attempt");
        }

        await RefusedAsync(
            "INSERT INTO tblfine (loan_id, entrance_id) SELECT loan_id, entrance_id FROM tblfine WHERE fine_id = @first",
            "uq_fine_loan");
        await RefusedAsync(
            "UPDATE tblfine SET receipt_number = (SELECT receipt_number FROM tblfine WHERE fine_id = @first) WHERE fine_id = @second",
            "uq_fine_receipt");
    }

    [Fact]
    public async Task Migration_FinesEarlierLateReturnsOnce()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        var script = await LoanRoutineTests.MigrationBodyAsync("0007_fines.sql");

        // As before this step: returns are not fined.
        await scene.Db.ExecuteAsync("DROP TRIGGER trg_loan_fine ON tblloan");
        var late = await scene.IssueAsync();
        await scene.ReturnAsync(late.Id, now: Now.AddDays(4));
        var onTime = await scene.IssueAsync();
        await scene.ReturnAsync(onTime.Id);
        var open = await scene.IssueAsync();
        (await FinesAsync(scene, late.Id)).Should().BeEmpty();

        await scene.Db.ExecuteAsync(script);
        await scene.Db.ExecuteAsync(script);

        (await FinesAsync(scene, late.Id)).Single().Should().BeEquivalentTo(
            new { DaysOverdue = 3, FineAmount = 150m, FineStatus = "Pending" });
        (await FinesAsync(scene, onTime.Id)).Should().BeEmpty();
        (await FinesAsync(scene, open.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Migration_RunAgain_DoesNotFineAReturnThatWasFree()
    {
        await using var scene = await Scene.CreateAsync(database, period: 1);
        await SetRateAsync(scene, 0);
        var loan = await scene.IssueAsync();
        await scene.ReturnAsync(loan.Id, now: Now.AddDays(4));
        await SetRateAsync(scene, 50);

        await scene.Db.ExecuteAsync(await LoanRoutineTests.MigrationBodyAsync("0007_fines.sql"));

        (await FinesAsync(scene, loan.Id)).Should().BeEmpty();
    }

    [Fact]
    public async Task Repository_MatchesTheRoutines()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true, period: 1);
        var fine = await LateReturnAsync(scene);
        var repo = new FineRepository(database);

        (await repo.GetAllAsync()).Should().Contain(f => f.FineId == fine.FineId);
        (await repo.GetByLoanAsync(fine.LoanId))!.FineId.Should().Be(fine.FineId);
        (await repo.ActionAsync(new FineWriteModel(fine.FineId, Now, null, "cash"), "PAY"))
            .Should().Be(new FineActionOutcome(1, null));
        (await repo.GetByIdAsync(fine.FineId))!.FineStatus.Should().Be("Paid");
        (await repo.ActionAsync(new FineWriteModel(fine.FineId, Now, "no", null), "WAIVE"))
            .Should().Be(new FineActionOutcome(99, "ALREADY_PAID"));
    }

    [Theory]
    [InlineData("PAY", "PAY", "ALREADY_PAID")]
    [InlineData("PAY", "WAIVE", "ALREADY_PAID")]
    [InlineData("WAIVE", "PAY", "WAIVED")]
    public async Task ConcurrentCalls_OnlyTheFirstSucceeds(string first, string second, string refusal)
    {
        await using var scene = await Scene.CreateAsync(database, commit: true, period: 1);
        var fine = await LateReturnAsync(scene);

        Task<FineActionOutcome> waiting;
        await using (var transaction = await scene.Db.BeginTransactionAsync())
        {
            (await CallAsync(scene.Db, first, fine.FineId, "reason")).VOut.Should().Be(1);

            waiting = Task.Run(() => new FineRepository(database).ActionAsync(
                new FineWriteModel(fine.FineId, Now, "reason", null), second));
            (await Task.WhenAny(waiting, Task.Delay(1000))).Should().NotBe(waiting, "the row is locked");

            await transaction.CommitAsync();
        }

        (await waiting.WaitAsync(TimeSpan.FromSeconds(10))).Should().Be(new FineActionOutcome(99, refusal));
    }

    [Fact]
    public async Task IssueWaitingForACopyBeingReturned_DoesNotDeadlockTheFine()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true, period: 1);
        var loan = await scene.IssueAsync();
        loan.VOut.Should().Be(1, loan.Reason);

        Task<LoanActionOutcome> waiting;
        await using (var transaction = await scene.Db.BeginTransactionAsync())
        {
            // The return's first lock. The issue then locks the member and waits for this copy.
            await scene.Db.ExecuteAsync("SELECT 1 FROM tblbook_copies WHERE book_copies_id = @id FOR UPDATE",
                new { id = scene.Seed.CopyId });
            waiting = Task.Run(() => new LoanRepository(database).ActionAsync(
                new LoanWriteModel(0, scene.Seed.MemberId, scene.Seed.Barcode, Now, null), "ISSUE"));
            (await Task.WhenAny(waiting, Task.Delay(2000))).Should().NotBe(waiting, "the copy is locked");

            // The fine refers to the member that the issue has locked.
            var returned = await scene.ReturnAsync(loan.Id, now: Now.AddDays(3));
            returned.VOut.Should().Be(1, returned.Reason);
            await transaction.CommitAsync();
        }

        (await waiting.WaitAsync(TimeSpan.FromSeconds(10))).VOut.Should().Be(1);
        (await FinesAsync(scene, loan.Id)).Should().ContainSingle();
    }

    private static Task SetRateAsync(Scene scene, decimal rate)
        => scene.Db.ExecuteAsync("UPDATE tblloan_setting SET fine_rate_per_day = @rate", new { rate });

    private static async Task<IEnumerable<FineModel>> FinesAsync(Scene scene, long loanId)
        => await scene.Db.QueryAsync<FineModel>("SELECT * FROM fn_get_fines(NULL, @loanId)", new { loanId });

    /// <summary>Issues the seeded copy and returns it two open days late.</summary>
    private static async Task<FineModel> LateReturnAsync(Scene scene)
    {
        var loan = await scene.IssueAsync();
        loan.VOut.Should().Be(1, loan.Reason);
        (await scene.ReturnAsync(loan.Id, now: Now.AddDays(3))).VOut.Should().Be(1);
        return (await FinesAsync(scene, loan.Id)).Single();
    }

    private sealed class Row
    {
        public int VOut { get; set; }
        public string? PReason { get; set; }
    }

    /// <summary>Called four days after the loan was issued, on Monday 9 March.</summary>
    private static async Task<FineActionOutcome> CallAsync(
        NpgsqlConnection db, string action, long id, string? waiveReason = null, string? notes = null)
    {
        var row = await db.QuerySingleAsync<Row>(
            "CALL sp_action_fine(0, NULL, @id, @now, @waiveReason, @notes, @action)",
            new { id, now = Now.AddDays(4), waiveReason, notes, action });
        return new FineActionOutcome(row.VOut, row.PReason);
    }
}
