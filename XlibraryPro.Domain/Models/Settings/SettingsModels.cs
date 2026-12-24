namespace XlibraryPro.Domain.Models.Settings;

public class LoanSettingModel
{
    public int     LoanPeriodDays { get; set; }
    public int     MaxBooks       { get; set; }
    public decimal FineRatePerDay { get; set; }
    public int     MaxRenewals    { get; set; }
}

/// <summary>Either one date, or every week on <see cref="RecurrenceDay"/> (0 = Sunday).</summary>
public class ClosedDayModel
{
    public long      CloseDayId    { get; set; }
    public DateOnly? CloseDate     { get; set; }
    public string?   Reason        { get; set; }
    public bool      IsRecurring   { get; set; }
    public int?      RecurrenceDay { get; set; }
}

public record ClosedDayActionOutcome(int VOut, long CloseDayId);
