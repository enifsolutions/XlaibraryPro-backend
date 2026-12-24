using XlibraryPro.Domain.Models.Settings;

namespace XlibraryPro.Application.Features.Settings.DTOs;

public class LoanSettingDto
{
    public int     LoanPeriodDays { get; set; }
    public int     MaxBooks       { get; set; }
    public decimal FineRatePerDay { get; set; }
    public int     MaxRenewals    { get; set; }

    public static LoanSettingDto From(LoanSettingModel m) => new()
    {
        LoanPeriodDays = m.LoanPeriodDays,
        MaxBooks       = m.MaxBooks,
        FineRatePerDay = m.FineRatePerDay,
        MaxRenewals    = m.MaxRenewals
    };
}

public class ClosedDayDto
{
    public long      CloseDayId    { get; set; }
    public DateOnly? CloseDate     { get; set; }
    public string?   Reason        { get; set; }
    public bool      IsRecurring   { get; set; }
    public int?      RecurrenceDay { get; set; }

    public static ClosedDayDto From(ClosedDayModel m) => new()
    {
        CloseDayId    = m.CloseDayId,
        CloseDate     = m.CloseDate,
        Reason        = m.Reason,
        IsRecurring   = m.IsRecurring,
        RecurrenceDay = m.RecurrenceDay
    };
}
