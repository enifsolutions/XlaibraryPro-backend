using XlibraryPro.Domain.Models.Loans;

namespace XlibraryPro.Domain.Interfaces;

/// <summary>Dates passed in as "today" are the library's local date.</summary>
public interface ILoanRepository
{
    Task<IEnumerable<LoanModel>> GetAllAsync(DateOnly today, CancellationToken ct = default);
    Task<IEnumerable<LoanModel>> GetOverdueAsync(DateOnly today, CancellationToken ct = default);
    Task<LoanModel?> GetByIdAsync(long id, DateOnly today, CancellationToken ct = default);
    Task<BorrowerModel?> GetBorrowerAsync(long entranceId, CancellationToken ct = default);
    Task<NewDueDateModel?> GetNewDueDateAsync(DateOnly today, CancellationToken ct = default);
    Task<LoanActionOutcome> ActionAsync(LoanWriteModel loan, string vAction, CancellationToken ct = default);
}
