using XlibraryPro.Domain.Models.Members;

namespace XlibraryPro.Domain.Interfaces;

public interface IMemberRepository
{
    Task<IEnumerable<MemberModel>> GetAllAsync(CancellationToken ct = default);
    Task<MemberDetailModel?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<IEnumerable<MemberModel>> SearchAsync(string term, CancellationToken ct = default);
    Task<MemberActionOutcome> ActionAsync(long id, MemberWriteModel member, string vAction, CancellationToken ct = default);
}
