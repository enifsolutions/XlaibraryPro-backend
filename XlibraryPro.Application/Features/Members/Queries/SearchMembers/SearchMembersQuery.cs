using MediatR;
using XlibraryPro.Application.Features.Members.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.Members.Queries.SearchMembers;

public record SearchMembersQuery(string? Term) : IRequest<IEnumerable<MemberDto>>;

public class SearchMembersHandler(IMemberRepository repo) : IRequestHandler<SearchMembersQuery, IEnumerable<MemberDto>>
{
    public async Task<IEnumerable<MemberDto>> Handle(SearchMembersQuery query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query.Term))
            return [];

        return (await repo.SearchAsync(query.Term.Trim(), ct)).Select(MemberDto.From);
    }
}
