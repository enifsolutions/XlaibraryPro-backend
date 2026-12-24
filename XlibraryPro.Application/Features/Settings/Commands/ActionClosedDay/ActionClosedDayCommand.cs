using MediatR;

namespace XlibraryPro.Application.Features.Settings.Commands.ActionClosedDay;

/// <summary>Adds, updates or removes a closed day. The controller sets <see cref="Id"/> and <see cref="VAction"/> from the route.</summary>
public record ActionClosedDayCommand : IRequest<ActionClosedDayResult>
{
    public long Id { get; init; }
    public DateOnly? CloseDate { get; init; }
    public string? Reason { get; init; }
    public bool IsRecurring { get; init; }
    public int? RecurrenceDay { get; init; }
    public string? VAction { get; init; }
}

/// <summary><see cref="Errors"/> is set only when validation failed and nothing was written.</summary>
public record ActionClosedDayResult(int VOut, long CloseDayId, IDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => VOut == 1;
}
