using System.Data;
using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Settings;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class LoanSettingRepository(IConnectionFactory db) : ILoanSettingRepository
{
    public async Task<LoanSettingModel?> GetAsync(CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<LoanSettingModel>(
            new CommandDefinition("SELECT * FROM fn_get_loan_settings()", cancellationToken: ct));
    }

    public async Task<int> ActionAsync(LoanSettingModel settings, string vAction, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        var p = new DynamicParameters();
        p.Add("v_out",               0, DbType.Int32, ParameterDirection.InputOutput);
        p.Add("p_loan_period_days",  settings.LoanPeriodDays);
        p.Add("p_max_books",         settings.MaxBooks);
        p.Add("p_fine_rate_per_day", settings.FineRatePerDay);
        p.Add("p_max_renewals",      settings.MaxRenewals);
        p.Add("p_action",            vAction);
        await conn.ExecuteAsync(new CommandDefinition(
            "sp_action_loan_setting", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return p.Get<int>("v_out");
    }
}

public class ClosedDayRepository(IConnectionFactory db) : IClosedDayRepository
{
    public async Task<IEnumerable<ClosedDayModel>> GetAllAsync(CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<ClosedDayModel>(
            new CommandDefinition("SELECT * FROM fn_get_closed_days()", cancellationToken: ct));
    }

    public async Task<ClosedDayModel?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryFirstOrDefaultAsync<ClosedDayModel>(
            new CommandDefinition("SELECT * FROM fn_get_closed_day(@p_close_day_id)", new { p_close_day_id = id }, cancellationToken: ct));
    }

    public async Task<ClosedDayActionOutcome> ActionAsync(ClosedDayModel day, string vAction, CancellationToken ct = default)
    {
        using var conn = db.CreateConnection();
        var p = new DynamicParameters();
        p.Add("v_out",            0,                 DbType.Int32, ParameterDirection.InputOutput);
        p.Add("p_id",             day.CloseDayId,    DbType.Int64, ParameterDirection.InputOutput);
        p.Add("p_close_date",     day.CloseDate,     DbType.Date);
        p.Add("p_reason",         day.Reason,        DbType.String);
        p.Add("p_is_recurring",   day.IsRecurring,   DbType.Boolean);
        p.Add("p_recurrence_day", day.RecurrenceDay, DbType.Int32);
        p.Add("p_action",         vAction);
        await conn.ExecuteAsync(new CommandDefinition(
            "sp_action_closed_day", p, commandType: CommandType.StoredProcedure, cancellationToken: ct));
        return new ClosedDayActionOutcome(p.Get<int>("v_out"), p.Get<long?>("p_id") ?? 0);
    }
}
