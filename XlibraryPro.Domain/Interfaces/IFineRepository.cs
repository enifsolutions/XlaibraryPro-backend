using XlibraryPro.Domain.Models.Fines;

namespace XlibraryPro.Domain.Interfaces;

public interface IFineRepository
{
    Task<IEnumerable<FineModel>> GetAllAsync(CancellationToken ct = default);
    Task<FineModel?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<FineModel?> GetByLoanAsync(long loanId, CancellationToken ct = default);
    Task<FineActionOutcome> ActionAsync(FineWriteModel fine, string vAction, CancellationToken ct = default);
}
