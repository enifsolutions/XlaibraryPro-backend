using FluentValidation;
using MediatR;

namespace XlibraryPro.Application.Common.Behaviours;

/// <summary>
/// Runs the validators of the master data commands only. An invalid command is answered
/// with 99, the value the write routines use for "not saved", and never reaches the database.
/// </summary>
public class MasterDataValidationBehaviour<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const string Scope = "XlibraryPro.Application.Features.MasterData.";
    private const int NotSaved = 99;

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        if (typeof(TResponse) != typeof(int)
            || typeof(TRequest).Namespace?.StartsWith(Scope, StringComparison.Ordinal) != true)
            return await next(ct);

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, ct);
            if (!result.IsValid)
                return (TResponse)(object)NotSaved;
        }

        return await next(ct);
    }
}
