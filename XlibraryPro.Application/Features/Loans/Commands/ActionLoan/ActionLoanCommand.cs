using MediatR;

namespace XlibraryPro.Application.Features.Loans.Commands.ActionLoan;

/// <summary>
/// ISSUE (member and barcode), RETURN (loan or barcode) or RENEW (loan).
/// The controller sets <see cref="Id"/> and <see cref="VAction"/> from the route.
/// </summary>
public record ActionLoanCommand : IRequest<ActionLoanResult>
{
    public long Id { get; init; }
    public long EntranceId { get; init; }
    public string? Barcode { get; init; }
    public string? Notes { get; init; }
    public string? VAction { get; init; }
}

/// <summary><see cref="Errors"/> says why the request was refused.</summary>
public record ActionLoanResult(int VOut, long LoanId, IDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => VOut == 1;
}
