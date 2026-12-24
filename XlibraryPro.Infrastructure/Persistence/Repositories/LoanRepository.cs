using System.Data;
using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Loans;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class LoanRepository(IConnectionFactory db, ICurrentLibrarian? current = null) : ILoanRepository
{
    public Task<IEnumerable<LoanModel>> GetAllAsync(DateOnly today, CancellationToken ct = default)
        => QueryAsync(today, null, false, ct);

    public Task<IEnumerable<LoanModel>> GetOverdueAsync(DateOnly today, CancellationToken ct = default)
        => QueryAsync(today, null, true, ct);

    public async Task<LoanModel?> GetByIdAsync(long id, DateOnly today, CancellationToken ct = default)
        => (await QueryAsync(today, id, false, ct)).FirstOrDefault();

    public async Task<BorrowerModel?> GetBorrowerAsync(long entranceId, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<BorrowerModel>(
            new CommandDefinition("SELECT * FROM fn_get_borrower(@p_entrance_id)", new { p_entrance_id = entranceId }, cancellationToken: ct));
    }

    public async Task<NewDueDateModel?> GetNewDueDateAsync(DateOnly today, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<NewDueDateModel>(
            new CommandDefinition("SELECT * FROM fn_get_new_due_date(@p_today)", new { p_today = today }, cancellationToken: ct));
    }

    public async Task<LoanActionOutcome> ActionAsync(LoanWriteModel loan, string vAction, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        await conn.OpenAsAsync(current, ct);
        var p = new DynamicParameters();
        p.Add("v_out",         0,               DbType.Int32,  ParameterDirection.InputOutput);
        p.Add("p_id",          loan.LoanId,     DbType.Int64,  ParameterDirection.InputOutput);
        p.Add("p_reason",      null,            DbType.String, ParameterDirection.InputOutput, size: 50);
        p.Add("p_entrance_id", loan.EntranceId, DbType.Int64);
        p.Add("p_barcode",     loan.Barcode,    DbType.String);
        // DateTime2 is "timestamp without time zone"; DateTime would be sent as timestamptz.
        p.Add("p_now",         loan.Now,        DbType.DateTime2);
        p.Add("p_notes",       loan.Notes,      DbType.String);
        p.Add("p_action",      vAction);
        await conn.ExecuteAsync(new CommandDefinition(
            "sp_action_loan", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return new LoanActionOutcome(p.Get<int>("v_out"), p.Get<long?>("p_id") ?? 0, p.Get<string?>("p_reason"));
    }

    private async Task<IEnumerable<LoanModel>> QueryAsync(DateOnly today, long? loanId, bool overdueOnly, CancellationToken ct)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<LoanModel>(new CommandDefinition(
            "SELECT * FROM fn_get_loans(@p_today, @p_loan_id, @p_overdue_only)",
            new { p_today = today, p_loan_id = loanId, p_overdue_only = overdueOnly },
            cancellationToken: ct));
    }
}
