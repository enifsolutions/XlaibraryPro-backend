using XlibraryPro.Domain.Models.Loans;

namespace XlibraryPro.Domain.Interfaces;

/// <summary>Dates passed in as "today" are the library's local date.</summary>
public interface ILoanRepository
{
    /// <summary>status is null (all), "active", "overdue" or "returned". A page past the end gives the last one.</summary>
    Task<LoanPage> GetPageAsync(DateOnly today, string? status, string? search, int page, int pageSize, CancellationToken ct = default);
    Task<LoanSummaryModel> GetSummaryAsync(DateOnly today, CancellationToken ct = default);
    Task<LoanModel?> GetByIdAsync(long id, DateOnly today, CancellationToken ct = default);
    Task<BorrowerModel?> GetBorrowerAsync(long entranceId, CancellationToken ct = default);
    Task<NewDueDateModel?> GetNewDueDateAsync(DateOnly today, CancellationToken ct = default);
    Task<LoanActionOutcome> ActionAsync(LoanWriteModel loan, string vAction, CancellationToken ct = default);
}
