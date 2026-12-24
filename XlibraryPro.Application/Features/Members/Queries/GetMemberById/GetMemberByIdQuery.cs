using MediatR;
using XlibraryPro.Application.Features.Members.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Members.Queries.GetMemberById;

public record GetMemberByIdQuery(long Id) : IRequest<MemberDetailDto?>;

public class GetMemberByIdHandler(IMemberRepository repo) : IRequestHandler<GetMemberByIdQuery, MemberDetailDto?>
{
    public async Task<MemberDetailDto?> Handle(GetMemberByIdQuery query, CancellationToken ct)
    {
        var member = await repo.GetByIdAsync(query.Id, ct);
        return member is null ? null : MemberDetailDto.From(member);
    }
}
