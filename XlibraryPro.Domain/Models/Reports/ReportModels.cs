namespace XlibraryPro.Domain.Models.Reports;

public class LibrarySummaryModel
{
    public int TotalBooks { get; set; }
    public int TotalCopies { get; set; }
    public int IssuedCopies { get; set; }
    public int TotalMembers { get; set; }
    public int ActiveMembers { get; set; }
    public int ActiveLoans { get; set; }
    public int OverdueLoans { get; set; }
    public decimal PendingFineAmount { get; set; }
    public int PendingFineCount { get; set; }
    public int LoansThisMonth { get; set; }
    public int LoansLastMonth { get; set; }
    public decimal FinesCollectedThisMonth { get; set; }
    public decimal FinesCollectedLastMonth { get; set; }
}

public class MonthlyActivityModel
{
    public DateOnly MonthStart { get; set; }
    public int Loans { get; set; }
    public int Returns { get; set; }
    public decimal FinesCollected { get; set; }
    public decimal FinesPending { get; set; }
}

public class BookTypeCountModel
{
    public string BookType { get; set; } = string.Empty;
    public int BookCount { get; set; }
}

public class TopBookModel
{
    public long BookId { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public int LoanCount { get; set; }
}

public class DashboardLoanModel
{
    public long LoanId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public string LoanStatus { get; set; } = string.Empty;
    public int DaysOverdue { get; set; }
}
