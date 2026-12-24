using System.Data;
using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Auth;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class AuthRepository(IConnectionFactory db) : IAuthRepository
{
    public async Task<LoginAttempt?> BeginLoginAsync(string email, DateTime now, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        var p = Output();
        p.Add("p_id",            null,  DbType.Int64,  ParameterDirection.InputOutput);
        p.Add("p_password_hash", null,  DbType.String, ParameterDirection.InputOutput, size: 500);
        p.Add("p_email",         email, DbType.String);
        // DateTime2 is "timestamp without time zone"; DateTime would be sent as timestamptz.
        p.Add("p_now",           now,   DbType.DateTime2);
        return await CallAsync(conn, "sp_begin_login", p, ct)
            ? new LoginAttempt(p.Get<long>("p_id"), p.Get<string>("p_password_hash"))
            : null;
    }

    public async Task<bool> CompleteLoginAsync(long librarianId, DateTime now, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        var p = Output();
        p.Add("p_id",  librarianId, DbType.Int64);
        p.Add("p_now", now,         DbType.DateTime2);
        return await CallAsync(conn, "sp_complete_login", p, ct);
    }

    public async Task<LibrarianModel?> GetAsync(long librarianId, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<LibrarianModel>(new CommandDefinition(
            "SELECT * FROM fn_get_librarian(@p_librarian_id)",
            new { p_librarian_id = librarianId },
            cancellationToken: ct));
    }

    public async Task<bool> IssueRefreshTokenAsync(long librarianId, string hash, DateTime now, DateTime expires, CancellationToken ct = default)
        => (await TokenActionAsync(librarianId, null, hash, now, expires, "ISSUE", ct)) is not null;

    public Task<long?> RotateRefreshTokenAsync(string hash, string newHash, DateTime now, DateTime expires, CancellationToken ct = default)
        => TokenActionAsync(null, hash, newHash, now, expires, "ROTATE", ct);

    public async Task<bool> RevokeRefreshTokenAsync(long librarianId, string hash, DateTime now, CancellationToken ct = default)
        => (await TokenActionAsync(librarianId, hash, null, now, null, "REVOKE", ct)) is not null;

    private async Task<long?> TokenActionAsync(
        long? librarianId, string? hash, string? newHash, DateTime now, DateTime? expires, string action, CancellationToken ct)
    {
        using var conn = db.CreateConnection();
        var p = Output();
        p.Add("p_librarian_id", librarianId, DbType.Int64,  ParameterDirection.InputOutput);
        p.Add("p_token_hash",   hash,        DbType.String);
        p.Add("p_new_hash",     newHash,     DbType.String);
        p.Add("p_now",          now,         DbType.DateTime2);
        p.Add("p_expires",      expires,     DbType.DateTime2);
        p.Add("p_action",       action);
        return await CallAsync(conn, "sp_action_refresh_token", p, ct) ? p.Get<long?>("p_librarian_id") : null;
    }

    private static DynamicParameters Output()
    {
        var p = new DynamicParameters();
        p.Add("v_out", 0, DbType.Int32, ParameterDirection.InputOutput);
        return p;
    }

    private static async Task<bool> CallAsync(IDbConnection conn, string routine, DynamicParameters p, CancellationToken ct)
    {
        await conn.ExecuteAsync(new CommandDefinition(
            routine, p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return p.Get<int>("v_out") == 1;
    }
}
