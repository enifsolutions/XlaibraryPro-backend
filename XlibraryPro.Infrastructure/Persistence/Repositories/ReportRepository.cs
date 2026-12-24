using Dapper;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Reports;
using XlibraryPro.Infrastructure.Configuration;

namespace XlibraryPro.Infrastructure.Persistence.Repositories;

public class ReportRepository(IConnectionFactory db) : IReportRepository
{
    public async Task<LibrarySummaryModel> GetSummaryAsync(DateOnly today, CancellationToken ct = default)
        => (await QueryAsync<LibrarySummaryModel>(
            "SELECT * FROM fn_get_library_summary(@p_today)", new { p_today = today }, ct)).Single();

    public Task<IEnumerable<MonthlyActivityModel>> GetMonthlyActivityAsync(DateOnly today, int months, CancellationToken ct = default)
        => QueryAsync<MonthlyActivityModel>(
            "SELECT * FROM fn_get_monthly_activity(@p_today, @p_months)",
            new { p_today = today, p_months = months }, ct);

    public Task<IEnumerable<BookTypeCountModel>> GetBooksByTypeAsync(CancellationToken ct = default)
        => QueryAsync<BookTypeCountModel>("SELECT * FROM fn_get_books_by_type()", null, ct);

    public Task<IEnumerable<TopBookModel>> GetTopBooksAsync(DateOnly from, DateOnly today, int limit, CancellationToken ct = default)
        => QueryAsync<TopBookModel>(
            "SELECT * FROM fn_get_top_books(@p_from, @p_today, @p_limit)",
            new { p_from = from, p_today = today, p_limit = limit }, ct);

    public Task<IEnumerable<DashboardLoanModel>> GetDashboardLoansAsync(DateOnly today, bool overdueOnly, int limit, CancellationToken ct = default)
        => QueryAsync<DashboardLoanModel>(
            "SELECT * FROM fn_get_dashboard_loans(@p_today, @p_overdue_only, @p_limit)",
            new { p_today = today, p_overdue_only = overdueOnly, p_limit = limit }, ct);

    private async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? args, CancellationToken ct)
    {
        using var conn = db.CreateConnection();
        return await conn.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct));
    }
}
