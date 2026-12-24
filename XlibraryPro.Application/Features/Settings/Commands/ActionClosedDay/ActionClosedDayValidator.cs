using FluentValidation;

namespace XlibraryPro.Application.Features.Settings.Commands.ActionClosedDay;

public class ActionClosedDayValidator : AbstractValidator<ActionClosedDayCommand>
{
    public ActionClosedDayValidator()
    {
        RuleFor(x => x.VAction).NotEmpty().Must(v => v is "ADD" or "UPDATE" or "DELETE")
            .WithMessage("VAction must be ADD, UPDATE or DELETE");
        RuleFor(x => x.Id).GreaterThan(0).When(x => x.VAction is "UPDATE" or "DELETE");

        When(x => x.VAction is "ADD" or "UPDATE", () =>
        {
            RuleFor(x => x.Reason).MaximumLength(300);
            RuleFor(x => x.CloseDate).NotNull().When(x => !x.IsRecurring);
            RuleFor(x => x.RecurrenceDay).NotNull().InclusiveBetween(0, 6).When(x => x.IsRecurring);
        });
    }
}
