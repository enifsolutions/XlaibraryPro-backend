using XlibraryPro.Domain.Models.Reports;

namespace XlibraryPro.Domain.Interfaces;

public interface IReportRepository
{
    Task<LibrarySummaryModel> GetSummaryAsync(DateOnly today, CancellationToken ct = default);
    Task<IEnumerable<MonthlyActivityModel>> GetMonthlyActivityAsync(DateOnly today, int months, CancellationToken ct = default);
    Task<IEnumerable<BookTypeCountModel>> GetBooksByTypeAsync(CancellationToken ct = default);
    Task<IEnumerable<TopBookModel>> GetTopBooksAsync(DateOnly from, DateOnly today, int limit, CancellationToken ct = default);
    Task<IEnumerable<DashboardLoanModel>> GetDashboardLoansAsync(DateOnly today, bool overdueOnly, int limit, CancellationToken ct = default);
}
