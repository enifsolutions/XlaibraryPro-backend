using MediatR;

namespace XlibraryPro.Application.Features.Fines.Commands.ActionFine;

/// <summary>
/// PAY (the whole amount) or WAIVE (with a reason).
/// The controller sets <see cref="Id"/> and <see cref="VAction"/> from the route.
/// </summary>
public record ActionFineCommand : IRequest<ActionFineResult>
{
    public long Id { get; init; }
    public string? Reason { get; init; }
    public string? Notes { get; init; }
    public string? VAction { get; init; }
}

/// <summary><see cref="Errors"/> says why the request was refused.</summary>
public record ActionFineResult(int VOut, long FineId, IDictionary<string, string[]>? Errors = null)
{
    public bool Succeeded => VOut == 1;
}
