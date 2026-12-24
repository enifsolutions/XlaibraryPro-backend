using MediatR;
using XlibraryPro.Application.Features.Settings.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Settings.Queries;

public record GetLoanSettingQuery : IRequest<LoanSettingDto?>;

public class GetLoanSettingHandler(ILoanSettingRepository repo) : IRequestHandler<GetLoanSettingQuery, LoanSettingDto?>
{
    public async Task<LoanSettingDto?> Handle(GetLoanSettingQuery query, CancellationToken ct)
    {
        var settings = await repo.GetAsync(ct);
        return settings is null ? null : LoanSettingDto.From(settings);
    }
}

public record GetClosedDaysQuery : IRequest<IEnumerable<ClosedDayDto>>;

public class GetClosedDaysHandler(IClosedDayRepository repo) : IRequestHandler<GetClosedDaysQuery, IEnumerable<ClosedDayDto>>
{
    public async Task<IEnumerable<ClosedDayDto>> Handle(GetClosedDaysQuery query, CancellationToken ct)
        => (await repo.GetAllAsync(ct)).Select(ClosedDayDto.From);
}

public record GetClosedDayByIdQuery(long Id) : IRequest<ClosedDayDto?>;

public class GetClosedDayByIdHandler(IClosedDayRepository repo) : IRequestHandler<GetClosedDayByIdQuery, ClosedDayDto?>
{
    public async Task<ClosedDayDto?> Handle(GetClosedDayByIdQuery query, CancellationToken ct)
    {
        var day = await repo.GetByIdAsync(query.Id, ct);
        return day is null ? null : ClosedDayDto.From(day);
    }
}
