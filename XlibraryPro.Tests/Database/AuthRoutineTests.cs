using Dapper;
using FluentAssertions;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Fines;
using XlibraryPro.Domain.Models.Loans;
using XlibraryPro.Infrastructure.Persistence.Repositories;
using Scene = XlibraryPro.Tests.Database.LoanRoutineTests.Scene;

namespace XlibraryPro.Tests.Database;

/// <summary>Lockout, refresh tokens and "who did it", against PostgreSQL.</summary>
[Collection(DatabaseCollection.Name)]
public class AuthRoutineTests(TestDatabase database)
{
    private static readonly DateTime Now = new(2026, 3, 5, 9, 0, 0);
    private readonly AuthRepository _repo = new(database);

    [Fact]
    public async Task FiveWrongAttempts_LockTheAccountForFifteenMinutes()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        for (var i = 0; i < 5; i++)
            (await _repo.BeginLoginAsync(user.Email, Now)).Should().NotBeNull();

        (await _repo.BeginLoginAsync(user.Email, Now)).Should().BeNull();
        (await _repo.BeginLoginAsync(user.Email, Now.AddMinutes(14))).Should().BeNull();
        (await _repo.BeginLoginAsync(user.Email, Now.AddMinutes(16))).Should().NotBeNull();
        (await user.FailedAttemptsAsync()).Should().Be(1, "a lock that has run out starts a new count");
    }

    [Fact]
    public async Task AttemptsAtTheSameTime_GetNoMoreThanFivePasswordChecks()
    {
        await using var user = await TestLibrarian.CreateAsync(database);

        var attempts = await Task.WhenAll(
            Enumerable.Range(0, 25).Select(_ => Task.Run(() => _repo.BeginLoginAsync(user.Email, Now))));

        attempts.Count(a => a is not null).Should().Be(5);
        (await user.FailedAttemptsAsync()).Should().Be(5);
    }

    [Fact]
    public async Task ARightPassword_ClearsTheCount()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        for (var i = 0; i < 5; i++)
            await _repo.BeginLoginAsync(user.Email, Now);

        (await _repo.CompleteLoginAsync(user.Id, Now)).Should().BeTrue();

        (await _repo.BeginLoginAsync(user.Email.ToUpperInvariant(), Now)).Should().NotBeNull();
        (await user.FailedAttemptsAsync()).Should().Be(1);
    }

    [Fact]
    public async Task UnknownAndInactiveAccounts_GetNoCheck()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        (await _repo.BeginLoginAsync("nobody@staff.test", Now)).Should().BeNull();

        await user.DeactivateAsync();

        (await _repo.BeginLoginAsync(user.Email, Now)).Should().BeNull();
        (await _repo.CompleteLoginAsync(user.Id, Now)).Should().BeFalse();
        (await _repo.IssueRefreshTokenAsync(user.Id, TestDatabase.Unique("h"), Now, Now.AddDays(7))).Should().BeFalse();
    }

    [Fact]
    public async Task AUsedToken_WorksAgainOnlyForAMoment_ThenRevokesTheFamily()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        var (first, second, third, late) = (Hash(), Hash(), Hash(), Hash());
        (await _repo.IssueRefreshTokenAsync(user.Id, first, Now, Now.AddDays(7))).Should().BeTrue();

        (await Rotate(first, second, Now)).Should().Be(user.Id);
        (await Rotate(first, third, Now.AddSeconds(30))).Should().Be(user.Id, "parallel requests share a token");
        (await Rotate(first, late, Now.AddMinutes(5))).Should().BeNull("a later reuse counts as stolen");

        (await Rotate(second, Hash(), Now.AddMinutes(5))).Should().BeNull();
        (await Rotate(third, Hash(), Now.AddMinutes(5))).Should().BeNull();
    }

    [Fact]
    public async Task ParallelRefreshes_WithOneToken_AllSucceed()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        var token = Hash();
        await _repo.IssueRefreshTokenAsync(user.Id, token, Now, Now.AddDays(7));

        var owners = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => Task.Run(() => Rotate(token, Hash(), Now))));

        owners.Should().AllBeEquivalentTo((long?)user.Id);
    }

    [Fact]
    public async Task SignOut_RevokesTheFamily_AndOnlyForItsOwner()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        await using var other = await TestLibrarian.CreateAsync(database);
        var (first, second) = (Hash(), Hash());
        await _repo.IssueRefreshTokenAsync(user.Id, first, Now, Now.AddDays(7));
        await Rotate(first, second, Now);

        (await _repo.RevokeRefreshTokenAsync(other.Id, second, Now)).Should().BeFalse();
        (await _repo.RevokeRefreshTokenAsync(user.Id, second, Now)).Should().BeTrue();

        (await Rotate(first, Hash(), Now)).Should().BeNull();
        (await Rotate(second, Hash(), Now)).Should().BeNull();
    }

    [Fact]
    public async Task ExpiredTokens_AndInactiveOwners_AreRefused()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        var token = Hash();
        await _repo.IssueRefreshTokenAsync(user.Id, token, Now, Now.AddDays(7));

        (await Rotate(token, Hash(), Now.AddDays(8))).Should().BeNull();

        await user.DeactivateAsync();
        (await Rotate(token, Hash(), Now)).Should().BeNull();
    }

    [Fact]
    public async Task APasswordChange_EndsEverySignIn()
    {
        await using var user = await TestLibrarian.CreateAsync(database);
        var token = Hash();
        await _repo.IssueRefreshTokenAsync(user.Id, token, Now, Now.AddDays(7));

        await using var db = await database.OpenAsync();
        (await db.ExecuteScalarAsync<int>(
            "CALL sp_action_librarian(0, 'Test', 'Staff', @email, 'new-hash', 'Librarian', true, 'UPDATE')",
            new { email = user.Email })).Should().Be(1);

        (await Rotate(token, Hash(), Now)).Should().BeNull();
        (await db.ExecuteScalarAsync<int>(
            "SELECT count(*) FROM tblrefresh_token WHERE token_hash = @token AND revoked_at IS NOT NULL",
            new { token })).Should().Be(1, "the row is kept, marked as revoked");
    }

    [Fact]
    public async Task LoansAndFines_RecordTheLibrarian()
    {
        await using var scene = await Scene.CreateAsync(database, commit: true, period: 1);
        await using var user = await TestLibrarian.CreateAsync(database);
        var loans = new LoanRepository(database, new Current(user.Id));
        var fines = new FineRepository(database, new Current(user.Id));
        var when = new DateTime(2026, 3, 5, 10, 0, 0);

        var issued = await loans.ActionAsync(
            new LoanWriteModel(0, scene.Seed.MemberId, scene.Seed.Barcode, when, null), "ISSUE");
        issued.VOut.Should().Be(1, issued.Reason);
        var renewed = await loans.ActionAsync(
            new LoanWriteModel(issued.LoanId, null, null, when.AddDays(1), null), "RENEW");
        renewed.VOut.Should().Be(1, renewed.Reason);
        (await scene.Db.ExecuteScalarAsync<long?>(
            "SELECT renewed_by FROM tblrenewal WHERE loan_id = @id", new { id = issued.LoanId })).Should().Be(user.Id);
        (await loans.ActionAsync(new LoanWriteModel(issued.LoanId, null, null, when.AddDays(3), null), "RETURN"))
            .VOut.Should().Be(1);
        var fine = (await fines.GetByLoanAsync(issued.LoanId))!;
        (await fines.ActionAsync(new FineWriteModel(fine.FineId, when.AddDays(3), "kind", null), "WAIVE"))
            .VOut.Should().Be(1);

        var row = await scene.Db.QuerySingleAsync<(long?, long?, long?)>(
            "SELECT l.issued_by, l.returned_by, f.waived_by FROM tblloan l JOIN tblfine f USING (loan_id) " +
            "WHERE l.loan_id = @id", new { id = issued.LoanId });
        row.Should().Be((user.Id, user.Id, user.Id));

        // A write without a librarian on a reused connection records nobody.
        var again = await new LoanRepository(database).ActionAsync(
            new LoanWriteModel(0, scene.Seed.MemberId, scene.Seed.Barcode, when.AddDays(4), null), "ISSUE");
        again.VOut.Should().Be(1, again.Reason);
        (await scene.Db.ExecuteScalarAsync<long?>(
            "SELECT issued_by FROM tblloan WHERE loan_id = @id", new { id = again.LoanId })).Should().BeNull();
    }

    private Task<long?> Rotate(string token, string next, DateTime now)
        => _repo.RotateRefreshTokenAsync(token, next, now, now.AddDays(7));

    private static string Hash() => Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

    private sealed class Current(long id) : ICurrentLibrarian
    {
        public long? Id => id;
    }
}

/// <summary>A committed librarian with a role, removed again afterwards.</summary>
internal sealed class TestLibrarian : IAsyncDisposable
{
    private readonly TestDatabase _database;

    private TestLibrarian(TestDatabase database, string email, long id)
    {
        _database = database;
        Email = email;
        Id = id;
    }

    public string Email { get; }
    public long Id { get; }

    public static async Task<TestLibrarian> CreateAsync(
        TestDatabase database, string role = "Librarian", string hash = "not-a-hash")
    {
        await using var db = await database.OpenAsync();
        var email = $"{TestDatabase.Unique("user")}@staff.test";
        (await db.ExecuteScalarAsync<int>(
            "CALL sp_action_librarian(0, 'Test', 'Staff', @email, @hash, @role, true, 'ADD')",
            new { email, hash, role })).Should().Be(1);
        var id = await db.ExecuteScalarAsync<long>(
            "SELECT librarian_id FROM tbllibrarian WHERE email = @email", new { email });
        return new TestLibrarian(database, email, id);
    }

    public Task<int> FailedAttemptsAsync() => ScalarAsync<int>(
        "SELECT failed_attempts FROM tbllibrarian WHERE librarian_id = @id");

    public Task DeactivateAsync() => ScalarAsync<int>(
        "UPDATE tbllibrarian SET is_active = false WHERE librarian_id = @id");

    private async Task<T?> ScalarAsync<T>(string sql)
    {
        await using var db = await _database.OpenAsync();
        return await db.ExecuteScalarAsync<T>(sql, new { id = Id });
    }

    public async ValueTask DisposeAsync()
        => await ScalarAsync<int>("DELETE FROM tbllibrarian WHERE librarian_id = @id");
}
