namespace XlibraryPro.Application.Features.Loans;

/// <summary>
/// The library's local time: that of the machine the API runs on. The database
/// server may be in another time zone, so it is never asked what day it is.
/// </summary>
public static class LibraryClock
{
    public static DateTime LibraryNow(this TimeProvider clock) => clock.GetLocalNow().DateTime;

    public static DateOnly LibraryToday(this TimeProvider clock) => DateOnly.FromDateTime(clock.LibraryNow());
}
