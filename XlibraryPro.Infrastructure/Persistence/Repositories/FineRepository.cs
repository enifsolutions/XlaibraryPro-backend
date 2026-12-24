using System.Data;
using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Fines;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class FineRepository(IConnectionFactory db, ICurrentLibrarian? current = null) : IFineRepository
{
    public Task<IEnumerable<FineModel>> GetAllAsync(CancellationToken ct = default)
        => QueryAsync(null, null, ct);

    public async Task<FineModel?> GetByIdAsync(long id, CancellationToken ct = default)
        => (await QueryAsync(id, null, ct)).FirstOrDefault();

    public async Task<FineModel?> GetByLoanAsync(long loanId, CancellationToken ct = default)
        => (await QueryAsync(null, loanId, ct)).FirstOrDefault();

    public async Task<FineActionOutcome> ActionAsync(FineWriteModel fine, string vAction, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        await conn.OpenAsAsync(current, ct);
        var p = new DynamicParameters();
        p.Add("v_out",          0,                DbType.Int32,  ParameterDirection.InputOutput);
        p.Add("p_reason",       null,             DbType.String, ParameterDirection.InputOutput, size: 50);
        p.Add("p_id",           fine.FineId,      DbType.Int64);
        // DateTime2 is "timestamp without time zone"; DateTime would be sent as timestamptz.
        p.Add("p_now",          fine.Now,         DbType.DateTime2);
        p.Add("p_waive_reason", fine.WaiveReason, DbType.String);
        p.Add("p_notes",        fine.Notes,       DbType.String);
        p.Add("p_action",       vAction);
        await conn.ExecuteAsync(new CommandDefinition(
            "sp_action_fine", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return new FineActionOutcome(p.Get<int>("v_out"), p.Get<string?>("p_reason"));
    }

    private async Task<IEnumerable<FineModel>> QueryAsync(long? fineId, long? loanId, CancellationToken ct)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<FineModel>(new CommandDefinition(
            "SELECT * FROM fn_get_fines(@p_fine_id, @p_loan_id)",
            new { p_fine_id = fineId, p_loan_id = loanId },
            cancellationToken: ct));
    }
}
