using MediatR;

namespace XlibraryPro.Application.Features.Settings.Commands.ActionLoanSetting;

/// <summary>
/// Replaces all loan rules. The controller sets <see cref="VAction"/>.
/// The values are nullable so that a missing one is refused instead of read as zero.
/// </summary>
public record ActionLoanSettingCommand : IRequest<ActionLoanSettingResult>
{
    public int? LoanPeriodDays { get; init; }
    public int? MaxBooks { get; init; }
    public decimal? FineRatePerDay { get; init; }
    public int? MaxRenewals { get; init; }
    public string? VAction { get; init; }
}

/// <summary><see cref="Errors"/> is set only when validation failed and nothing was written.</summary>
public record ActionLoanSettingResult(int VOut, IDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => VOut == 1;
}
