using MediatR;
using XlibraryPro.Application.Features.Fines.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Fines.Queries;

public record GetAllFinesQuery : IRequest<IEnumerable<FineDto>>;
public record GetFineByIdQuery(long Id) : IRequest<FineDto?>;
public record GetFineByLoanQuery(long LoanId) : IRequest<FineDto?>;

public class GetAllFinesHandler(IFineRepository repo) : IRequestHandler<GetAllFinesQuery, IEnumerable<FineDto>>
{
    public async Task<IEnumerable<FineDto>> Handle(GetAllFinesQuery request, CancellationToken ct)
        => (await repo.GetAllAsync(ct)).Select(FineDto.From);
}

public class GetFineByIdHandler(IFineRepository repo) : IRequestHandler<GetFineByIdQuery, FineDto?>
{
    public async Task<FineDto?> Handle(GetFineByIdQuery request, CancellationToken ct)
    {
        var fine = await repo.GetByIdAsync(request.Id, ct);
        return fine is null ? null : FineDto.From(fine);
    }
}

public class GetFineByLoanHandler(IFineRepository repo) : IRequestHandler<GetFineByLoanQuery, FineDto?>
{
    public async Task<FineDto?> Handle(GetFineByLoanQuery request, CancellationToken ct)
    {
        var fine = await repo.GetByLoanAsync(request.LoanId, ct);
        return fine is null ? null : FineDto.From(fine);
    }
}
