using MediatR;
using XlibraryPro.Application.Features.Members.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Members.Queries.GetAllMembers;

public record GetAllMembersQuery : IRequest<IEnumerable<MemberDto>>;

public class GetAllMembersHandler(IMemberRepository repo) : IRequestHandler<GetAllMembersQuery, IEnumerable<MemberDto>>
{
    public async Task<IEnumerable<MemberDto>> Handle(GetAllMembersQuery query, CancellationToken ct)
        => (await repo.GetAllAsync(ct)).Select(MemberDto.From);
}
