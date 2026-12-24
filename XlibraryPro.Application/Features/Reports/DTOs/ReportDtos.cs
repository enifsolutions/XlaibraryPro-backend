using XlibraryPro.Domain.Models.Reports;

namespace XlibraryPro.Application.Features.Reports.DTOs;

public record LibrarySummaryDto(
    int TotalBooks, int TotalCopies, int IssuedCopies, int TotalMembers, int ActiveMembers,
    int ActiveLoans, int OverdueLoans, decimal PendingFineAmount, int PendingFineCount,
    int LoansThisMonth, int LoansLastMonth, decimal FinesCollectedThisMonth, decimal FinesCollectedLastMonth)
{
    public static LibrarySummaryDto From(LibrarySummaryModel s) => new(
        s.TotalBooks, s.TotalCopies, s.IssuedCopies, s.TotalMembers, s.ActiveMembers,
        s.ActiveLoans, s.OverdueLoans, s.PendingFineAmount, s.PendingFineCount,
        s.LoansThisMonth, s.LoansLastMonth, s.FinesCollectedThisMonth, s.FinesCollectedLastMonth);
}

public record MonthlyActivityDto(DateOnly MonthStart, int Loans, int Returns, decimal FinesCollected, decimal FinesPending)
{
    public static MonthlyActivityDto From(MonthlyActivityModel m)
        => new(m.MonthStart, m.Loans, m.Returns, m.FinesCollected, m.FinesPending);
}

public record BookTypeCountDto(string BookType, int BookCount);

public record TopBookDto(long BookId, string BookTitle, int LoanCount);

public record DashboardLoanDto(long LoanId, string MemberName, string BookTitle, DateOnly DueDate, string LoanStatus, int DaysOverdue)
{
    public static DashboardLoanDto From(DashboardLoanModel l)
        => new(l.LoanId, l.MemberName, l.BookTitle, l.DueDate, l.LoanStatus, l.DaysOverdue);
}
