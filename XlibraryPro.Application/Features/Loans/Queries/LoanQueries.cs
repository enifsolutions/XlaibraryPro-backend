using MediatR;
using XlibraryPro.Application.Features.Loans.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Loans.Queries;

public record GetAllLoansQuery : IRequest<IEnumerable<LoanDto>>;
public record GetOverdueLoansQuery : IRequest<IEnumerable<LoanDto>>;
public record GetLoanByIdQuery(long Id) : IRequest<LoanDto?>;
public record GetBorrowerQuery(long EntranceId) : IRequest<BorrowerDto?>;
public record GetNewDueDateQuery : IRequest<NewDueDateDto?>;

public class GetAllLoansHandler(ILoanRepository repo, TimeProvider clock)
    : IRequestHandler<GetAllLoansQuery, IEnumerable<LoanDto>>
{
    public async Task<IEnumerable<LoanDto>> Handle(GetAllLoansQuery request, CancellationToken ct)
        => (await repo.GetAllAsync(clock.LibraryToday(), ct)).Select(LoanDto.From);
}

public class GetOverdueLoansHandler(ILoanRepository repo, TimeProvider clock)
    : IRequestHandler<GetOverdueLoansQuery, IEnumerable<LoanDto>>
{
    public async Task<IEnumerable<LoanDto>> Handle(GetOverdueLoansQuery request, CancellationToken ct)
        => (await repo.GetOverdueAsync(clock.LibraryToday(), ct)).Select(LoanDto.From);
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
