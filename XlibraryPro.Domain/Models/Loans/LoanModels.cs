namespace XlibraryPro.Domain.Models.Loans;

public class LoanModel
{
    public long LoanId { get; set; }
    public long EntranceId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? MemberPhone { get; set; }
    public long BookCopiesId { get; set; }
    public string? Barcode { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public string LoanStatus { get; set; } = string.Empty;
    public int RenewalCount { get; set; }
    public int MaxRenewals { get; set; }
    public bool IsOverdue { get; set; }
    public int DaysOverdue { get; set; }
}

public class LoanPageRow : LoanModel
{
    public long TotalCount { get; set; }
}

/// <summary>One page of loans, and how many match in all.</summary>
public record LoanPage(IReadOnlyList<LoanModel> Items, long Total);

public class LoanSummaryModel
{
    public int TotalLoans { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public int ReturnedLoans { get; set; }
    public int OverdueMembers { get; set; }
    public int OverdueDays { get; set; }
    public int MaxDaysOverdue { get; set; }
}

public class BorrowerModel
{
    public long EntranceId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? MemberStatus { get; set; }
    public string? BatchName { get; set; }
    public int? SchoolYear { get; set; }
    public string? Colour { get; set; }
    public int OpenLoans { get; set; }
    public int MaxBooks { get; set; }
}

public class NewDueDateModel
{
    public DateOnly? DueDate { get; set; }
    public int LoanPeriodDays { get; set; }
}

/// <summary>Input of sp_action_loan. <see cref="Now"/> is the library's local time.</summary>
public record LoanWriteModel(long LoanId, long? EntranceId, string? Barcode, DateTime Now, string? Notes);

/// <summary><see cref="Reason"/> is a code that says why the routine refused.</summary>
public record LoanActionOutcome(int VOut, long LoanId, string? Reason);
