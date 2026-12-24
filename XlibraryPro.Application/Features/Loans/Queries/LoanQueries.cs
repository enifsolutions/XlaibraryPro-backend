using MediatR;
using XlibraryPro.Application.Features.Loans.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Loans.Queries;

/// <summary>
/// One page of loans. Status is null, "active", "overdue" or "returned". Members' phone numbers
/// are left out unless IncludePhone is set, which only the overdue list does (D-51).
/// </summary>
public record GetLoansQuery(
    string? Status = null, string? Search = null, int Page = 1, int PageSize = GetLoansQuery.DefaultPageSize,
    bool IncludePhone = false)
    : IRequest<LoanListDto>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
public record GetLoanSummaryQuery : IRequest<LoanSummaryDto>;
public record GetLoanByIdQuery(long Id) : IRequest<LoanDto?>;
public record GetBorrowerQuery(long EntranceId) : IRequest<BorrowerDto?>;
public record GetNewDueDateQuery : IRequest<NewDueDateDto?>;

public class GetLoansHandler(ILoanRepository repo, TimeProvider clock) : IRequestHandler<GetLoansQuery, LoanListDto>
{
    public async Task<LoanListDto> Handle(GetLoansQuery request, CancellationToken ct)
    {
        var page = await repo.GetPageAsync(
            clock.LibraryToday(), request.Status, request.Search, Math.Max(request.Page, 1),
            Math.Clamp(request.PageSize, 1, GetLoansQuery.MaxPageSize), ct);
        var items = page.Items.Select(LoanDto.From);
        if (!request.IncludePhone)
            items = items.Select(l => l with { MemberPhone = null });
        return new LoanListDto(items.ToList(), page.Total);
    }
}

public class GetLoanSummaryHandler(ILoanRepository repo, TimeProvider clock)
    : IRequestHandler<GetLoanSummaryQuery, LoanSummaryDto>
{
    public async Task<LoanSummaryDto> Handle(GetLoanSummaryQuery request, CancellationToken ct)
        => LoanSummaryDto.From(await repo.GetSummaryAsync(clock.LibraryToday(), ct));
}

public class GetLoanByIdHandler(ILoanRepository repo, TimeProvider clock)
    : IRequestHandler<GetLoanByIdQuery, LoanDto?>
{
    public async Task<LoanDto?> Handle(GetLoanByIdQuery request, CancellationToken ct)
    {
        var loan = await repo.GetByIdAsync(request.Id, clock.LibraryToday(), ct);
        return loan is null ? null : LoanDto.From(loan);
    }
}

public class GetBorrowerHandler(ILoanRepository repo) : IRequestHandler<GetBorrowerQuery, BorrowerDto?>
{
    public async Task<BorrowerDto?> Handle(GetBorrowerQuery request, CancellationToken ct)
    {
        var borrower = await repo.GetBorrowerAsync(request.EntranceId, ct);
        return borrower is null ? null : BorrowerDto.From(borrower);
    }
}

public class GetNewDueDateHandler(ILoanRepository repo, TimeProvider clock)
    : IRequestHandler<GetNewDueDateQuery, NewDueDateDto?>
{
    public async Task<NewDueDateDto?> Handle(GetNewDueDateQuery request, CancellationToken ct)
    {
        var result = await repo.GetNewDueDateAsync(clock.LibraryToday(), ct);
        return result is null ? null : new NewDueDateDto(result.DueDate, result.LoanPeriodDays);
    }
}
