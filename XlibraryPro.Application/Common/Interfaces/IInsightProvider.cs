namespace XlibraryPro.Application.Common.Interfaces;

/// <summary>
/// Everything an insight provider may see, and it may leave this machine. It holds counts and
/// amounts only: no names, IDs, titles or other text from any record. Do not add strings.
/// </summary>
public sealed record InsightData(
    int DayOfMonth,
    int TotalBooks,
    int TotalCopies,
    int IssuedCopies,
    int TotalMembers,
    int ActiveMembers,
    int ActiveLoans,
    int OverdueLoans,
    decimal PendingFineAmount,
    int PendingFineCount,
    int LoansThisMonth,
    int LoansLastMonth,
    decimal FinesCollectedThisMonth,
    decimal FinesCollectedLastMonth,
    IReadOnlyList<InsightMonth> Months);

/// <summary>MonthsAgo 0 is the current, unfinished month.</summary>
public sealed record InsightMonth(int MonthsAgo, int Loans, int Returns, decimal FinesCollected, decimal FinesPending);

public static class InsightSources
{
    public const string Ai = "ai";
    public const string BuiltIn = "built-in";
}

public sealed record Insights(string Source, IReadOnlyList<string> Items);

public interface IInsightProvider
{
    Task<Insights> GetInsightsAsync(InsightData data, CancellationToken ct = default);
}
