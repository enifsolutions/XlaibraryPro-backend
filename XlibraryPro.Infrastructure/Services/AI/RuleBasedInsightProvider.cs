using System.Globalization;
using XlibraryPro.Application.Common.Interfaces;

namespace XlibraryPro.Infrastructure.Services.AI;

/// <summary>Fixed rules worked out on this machine; used when no API key is set and when a call fails.</summary>
public class RuleBasedInsightProvider : IInsightProvider
{
    public Task<Insights> GetInsightsAsync(InsightData data, CancellationToken ct = default)
        => Task.FromResult(Build(data));

    public static Insights Build(InsightData d)
    {
        var items = new List<string>();

        if (d.OverdueLoans > 0)
        {
            var share = d.ActiveLoans > 0 ? (int)Math.Round(100.0 * d.OverdueLoans / d.ActiveLoans) : 0;
            var verb = d.OverdueLoans == 1 ? "is" : "are";
            var advice = d.OverdueLoans == 1 ? "Follow it up soon." : "Follow up the oldest ones first.";
            items.Add($"{d.OverdueLoans} of {d.ActiveLoans} open {Loans(d.ActiveLoans)} ({share}%) {verb} overdue. {advice}");
        }
        else if (d.ActiveLoans > 0)
        {
            items.Add(d.ActiveLoans == 1
                ? "The 1 open loan is not overdue."
                : $"None of the {d.ActiveLoans} open loans is overdue.");
        }

        if (d.PendingFineCount > 0)
            items.Add($"Rs {Money(d.PendingFineAmount)} in unpaid fines is waiting on {d.PendingFineCount} {(d.PendingFineCount == 1 ? "record" : "records")}.");

        if (d.LoansThisMonth > 0 || d.LoansLastMonth > 0)
            items.Add($"{d.LoansThisMonth} {Loans(d.LoansThisMonth)} issued so far this month, against {d.LoansLastMonth} in the whole of last month.");

        if (d.TotalCopies > 0)
        {
            var issued = (int)Math.Round(100.0 * d.IssuedCopies / d.TotalCopies);
            items.Add(issued >= 80
                ? $"{issued}% of copies are out on loan. Popular titles may need more copies."
                : $"{issued}% of copies are out on loan.");
        }

        if (items.Count == 0)
            items.Add("There is not enough activity yet to show insights.");

        return new Insights(InsightSources.BuiltIn, items);
    }

    private static string Loans(int count) => count == 1 ? "loan" : "loans";

    private static string Money(decimal amount)
        => amount.ToString(amount == Math.Truncate(amount) ? "#,##0" : "#,##0.00", CultureInfo.InvariantCulture);
}
