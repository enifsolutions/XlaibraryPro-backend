using FluentValidation;

namespace XlibraryPro.Application.Features.Settings.Commands.ActionLoanSetting;

/// <summary>Ranges match the tblloan_setting checks.</summary>
public class ActionLoanSettingValidator : AbstractValidator<ActionLoanSettingCommand>
{
    public ActionLoanSettingValidator()
    {
        RuleFor(x => x.VAction).NotEmpty().Must(v => v == "UPDATE").WithMessage("VAction must be UPDATE");
        RuleFor(x => x.LoanPeriodDays).NotNull().InclusiveBetween(1, 365);
        RuleFor(x => x.MaxBooks).NotNull().InclusiveBetween(1, 50);
        RuleFor(x => x.FineRatePerDay).NotNull().InclusiveBetween(0m, 100_000m).PrecisionScale(8, 2, true);
        RuleFor(x => x.MaxRenewals).NotNull().InclusiveBetween(0, 10);
    }
}
