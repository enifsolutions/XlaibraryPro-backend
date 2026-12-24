using FluentAssertions;
using Moq;
using XlibraryPro.Application.Features.Reports.Queries;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Reports;

namespace XlibraryPro.Tests.Reports;

public class ReportHandlerTests
{
    private readonly Mock<IReportRepository> _repo = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero));
    private static readonly DateOnly Today = new(2026, 3, 5);

    [Theory]
    [InlineData("2026-03-05", "2025-10-01")]
    [InlineData("2026-12-31", "2026-07-01")]
    [InlineData("2026-01-01", "2025-08-01")]
    public void Period_CoversSixCalendarMonths(string today, string first)
        => ReportPeriod.FirstDay(DateOnly.Parse(today)).Should().Be(DateOnly.Parse(first));

    [Fact]
    public async Task Summary_IsAskedForTheLibrarysToday()
    {
        _repo.Setup(r => r.GetSummaryAsync(Today, default))
            .ReturnsAsync(new LibrarySummaryModel { ActiveLoans = 4, OverdueLoans = 1, PendingFineAmount = 12.5m });

        var result = await new GetLibrarySummaryHandler(_repo.Object, _clock).Handle(new(), default);

        result.Should().BeEquivalentTo(new { ActiveLoans = 4, OverdueLoans = 1, PendingFineAmount = 12.5m });
    }

    [Fact]
    public async Task TopBooks_AreTheFiveOfTheSameSixMonths()
    {
        _repo.Setup(r => r.GetTopBooksAsync(new DateOnly(2025, 10, 1), Today, 5, default))
            .ReturnsAsync([new TopBookModel { BookId = 7, BookTitle = "A", LoanCount = 3 }]);

        var result = await new GetTopBooksHandler(_repo.Object, _clock).Handle(new(), default);

        result.Should().ContainSingle().Which.LoanCount.Should().Be(3);
    }

    [Fact]
    public async Task DashboardLists_AreShortAndSeparate()
    {
        _repo.Setup(r => r.GetDashboardLoansAsync(Today, false, 6, default))
            .ReturnsAsync([new DashboardLoanModel { LoanId = 1, LoanStatus = "Returned" }]);
        _repo.Setup(r => r.GetDashboardLoansAsync(Today, true, 5, default))
            .ReturnsAsync([new DashboardLoanModel { LoanId = 2, LoanStatus = "Overdue", DaysOverdue = 2 }]);

        var recent = await new GetRecentLoansHandler(_repo.Object, _clock).Handle(new(), default);
        var overdue = await new GetOverdueNowHandler(_repo.Object, _clock).Handle(new(), default);

        recent.Should().ContainSingle().Which.LoanId.Should().Be(1);
        overdue.Should().ContainSingle().Which.DaysOverdue.Should().Be(2);
    }
}

/// <summary>A clock that stands still until it is moved; local time is UTC.</summary>
internal sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
