using MediatR;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Application.Features.Loans;
using XlibraryPro.Application.Features.Reports.Queries;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.AI.Queries.GetDashboardInsights;

public record GetDashboardInsightsQuery : IRequest<Insights>;

public class GetDashboardInsightsHandler(IReportRepository repo, IInsightProvider provider, TimeProvider clock)
    : IRequestHandler<GetDashboardInsightsQuery, Insights>
{
    public async Task<Insights> Handle(GetDashboardInsightsQuery request, CancellationToken ct)
    {
        var today = clock.LibraryToday();
        var s = await repo.GetSummaryAsync(today, ct);
        var months = await repo.GetMonthlyActivityAsync(today, ReportPeriod.Months, ct);

        // Only numbers are copied across; see InsightData.
        var data = new InsightData(
            today.Day, s.TotalBooks, s.TotalCopies, s.IssuedCopies, s.TotalMembers, s.ActiveMembers,
            s.ActiveLoans, s.OverdueLoans, s.PendingFineAmount, s.PendingFineCount,
            s.LoansThisMonth, s.LoansLastMonth, s.FinesCollectedThisMonth, s.FinesCollectedLastMonth,
            months.Select(m => new InsightMonth(
                (today.Year - m.MonthStart.Year) * 12 + today.Month - m.MonthStart.Month,
                m.Loans, m.Returns, m.FinesCollected, m.FinesPending)).ToList());

        return await provider.GetInsightsAsync(data, ct);
    }
}
