using XlibraryPro.Domain.Models.Loans;

namespace XlibraryPro.Application.Features.Loans.DTOs;

/// <summary>The rows of one page. The API sends Total as the X-Total-Count header.</summary>
public record LoanListDto(IReadOnlyList<LoanDto> Items, long Total);

public record LoanSummaryDto(
    int TotalLoans, int ActiveLoans, int OverdueLoans, int ReturnedLoans,
    int OverdueMembers, int OverdueDays, int MaxDaysOverdue)
{
    public static LoanSummaryDto From(LoanSummaryModel s) => new(
        s.TotalLoans, s.ActiveLoans, s.OverdueLoans, s.ReturnedLoans, s.OverdueMembers, s.OverdueDays, s.MaxDaysOverdue);
}

/// <summary><see cref="MemberPhone"/> is set on the overdue list only.</summary>
public record LoanDto(
    long LoanId,
    long EntranceId,
    string MemberName,
    string? MemberPhone,
    long BookCopiesId,
    string? Barcode,
    string BookTitle,
    DateOnly IssueDate,
    DateOnly DueDate,
    DateOnly? ReturnDate,
    string LoanStatus,
    int RenewalCount,
    int MaxRenewals,
    bool IsOverdue,
    int DaysOverdue)
{
    public static LoanDto From(LoanModel l) => new(
        l.LoanId, l.EntranceId, l.MemberName, l.MemberPhone, l.BookCopiesId, l.Barcode, l.BookTitle,
        l.IssueDate, l.DueDate, l.ReturnDate, l.LoanStatus, l.RenewalCount, l.MaxRenewals,
        l.IsOverdue, l.DaysOverdue);
}

public record BorrowerDto(
    long EntranceId,
    string MemberName,
    string? MemberStatus,
    string? BatchName,
    int? SchoolYear,
    string? Colour,
    int OpenLoans,
    int MaxBooks)
{
    public static BorrowerDto From(BorrowerModel b) => new(
        b.EntranceId, b.MemberName, b.MemberStatus, b.BatchName, b.SchoolYear, b.Colour, b.OpenLoans, b.MaxBooks);
}

public record NewDueDateDto(DateOnly? DueDate, int LoanPeriodDays);
