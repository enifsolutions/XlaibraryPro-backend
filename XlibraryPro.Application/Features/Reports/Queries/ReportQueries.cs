using MediatR;
using XlibraryPro.Application.Features.Loans;
using XlibraryPro.Application.Features.Reports.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Reports.Queries;

public static class ReportPeriod
{
    /// <summary>Calendar months covered by the charts, the current one included.</summary>
    public const int Months = 6;

    public const int TopBooks = 5;
    public const int RecentLoans = 6;
    public const int OverdueNow = 5;

    public static DateOnly FirstDay(DateOnly today)
        => new DateOnly(today.Year, today.Month, 1).AddMonths(1 - Months);
}

public record GetLibrarySummaryQuery : IRequest<LibrarySummaryDto>;
public record GetMonthlyActivityQuery : IRequest<IEnumerable<MonthlyActivityDto>>;
public record GetBooksByTypeQuery : IRequest<IEnumerable<BookTypeCountDto>>;
public record GetTopBooksQuery : IRequest<IEnumerable<TopBookDto>>;
public record GetRecentLoansQuery : IRequest<IEnumerable<DashboardLoanDto>>;
public record GetOverdueNowQuery : IRequest<IEnumerable<DashboardLoanDto>>;

public class GetLibrarySummaryHandler(IReportRepository repo, TimeProvider clock)
    : IRequestHandler<GetLibrarySummaryQuery, LibrarySummaryDto>
{
    public async Task<LibrarySummaryDto> Handle(GetLibrarySummaryQuery request, CancellationToken ct)
        => LibrarySummaryDto.From(await repo.GetSummaryAsync(clock.LibraryToday(), ct));
}

public class GetMonthlyActivityHandler(IReportRepository repo, TimeProvider clock)
    : IRequestHandler<GetMonthlyActivityQuery, IEnumerable<MonthlyActivityDto>>
{
    public async Task<IEnumerable<MonthlyActivityDto>> Handle(GetMonthlyActivityQuery request, CancellationToken ct)
        => (await repo.GetMonthlyActivityAsync(clock.LibraryToday(), ReportPeriod.Months, ct))
            .Select(MonthlyActivityDto.From);
}

public class GetBooksByTypeHandler(IReportRepository repo)
    : IRequestHandler<GetBooksByTypeQuery, IEnumerable<BookTypeCountDto>>
{
    public async Task<IEnumerable<BookTypeCountDto>> Handle(GetBooksByTypeQuery request, CancellationToken ct)
        => (await repo.GetBooksByTypeAsync(ct)).Select(t => new BookTypeCountDto(t.BookType, t.BookCount));
}

public class GetTopBooksHandler(IReportRepository repo, TimeProvider clock)
    : IRequestHandler<GetTopBooksQuery, IEnumerable<TopBookDto>>
{
    public async Task<IEnumerable<TopBookDto>> Handle(GetTopBooksQuery request, CancellationToken ct)
    {
        var today = clock.LibraryToday();
        var books = await repo.GetTopBooksAsync(ReportPeriod.FirstDay(today), today, ReportPeriod.TopBooks, ct);
        return books.Select(b => new TopBookDto(b.BookId, b.BookTitle, b.LoanCount));
    }
}

public class GetRecentLoansHandler(IReportRepository repo, TimeProvider clock)
    : IRequestHandler<GetRecentLoansQuery, IEnumerable<DashboardLoanDto>>
{
    public async Task<IEnumerable<DashboardLoanDto>> Handle(GetRecentLoansQuery request, CancellationToken ct)
        => (await repo.GetDashboardLoansAsync(clock.LibraryToday(), false, ReportPeriod.RecentLoans, ct))
            .Select(DashboardLoanDto.From);
}

public class GetOverdueNowHandler(IReportRepository repo, TimeProvider clock)
    : IRequestHandler<GetOverdueNowQuery, IEnumerable<DashboardLoanDto>>
{
    public async Task<IEnumerable<DashboardLoanDto>> Handle(GetOverdueNowQuery request, CancellationToken ct)
        => (await repo.GetDashboardLoansAsync(clock.LibraryToday(), true, ReportPeriod.OverdueNow, ct))
            .Select(DashboardLoanDto.From);
}
