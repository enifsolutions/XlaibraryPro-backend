using FluentValidation;
using MediatR;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Settings;

namespace XlibraryPro.Application.Features.Settings.Commands.ActionLoanSetting;

public class ActionLoanSettingHandler(ILoanSettingRepository repo, IValidator<ActionLoanSettingCommand> validator)
    : IRequestHandler<ActionLoanSettingCommand, ActionLoanSettingResult>
{
    public async Task<ActionLoanSettingResult> Handle(ActionLoanSettingCommand cmd, CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(cmd, ct);
        if (!validation.IsValid)
            return new ActionLoanSettingResult(99, validation.ToDictionary());

        var settings = new LoanSettingModel
        {
            LoanPeriodDays = cmd.LoanPeriodDays!.Value,
            MaxBooks       = cmd.MaxBooks!.Value,
            FineRatePerDay = cmd.FineRatePerDay!.Value,
            MaxRenewals    = cmd.MaxRenewals!.Value
        };

        return new ActionLoanSettingResult(await repo.ActionAsync(settings, cmd.VAction!, ct));
    }
}
