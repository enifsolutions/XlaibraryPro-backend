using FluentValidation;
using MediatR;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Settings;

namespace XlibraryPro.Application.Features.Settings.Commands.ActionClosedDay;

public class ActionClosedDayHandler(IClosedDayRepository repo, IValidator<ActionClosedDayCommand> validator)
    : IRequestHandler<ActionClosedDayCommand, ActionClosedDayResult>
{
    public async Task<ActionClosedDayResult> Handle(ActionClosedDayCommand cmd, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
            return new ActionClosedDayResult(99, cmd.Id, validation.ToDictionary());

        var day = new ClosedDayModel
        {
            CloseDayId    = cmd.Id,
            CloseDate     = cmd.IsRecurring ? null : cmd.CloseDate,
            Reason        = string.IsNullOrWhiteSpace(cmd.Reason) ? null : cmd.Reason.Trim(),
            IsRecurring   = cmd.IsRecurring,
            RecurrenceDay = cmd.IsRecurring ? cmd.RecurrenceDay : null
        };

        var outcome = await repo.ActionAsync(day, cmd.VAction!, ct);
        return new ActionClosedDayResult(outcome.VOut, outcome.CloseDayId);
    }
}
