using XlibraryPro.Domain.Models.Settings;

namespace XlibraryPro.Domain.Interfaces;

public interface ILoanSettingRepository
{
    Task<LoanSettingModel?> GetAsync(CancellationToken ct = default);
    Task<int> ActionAsync(LoanSettingModel settings, string vAction, CancellationToken ct = default);
}

public interface IClosedDayRepository
{
    Task<IEnumerable<ClosedDayModel>> GetAllAsync(CancellationToken ct = default);
    Task<ClosedDayModel?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<ClosedDayActionOutcome> ActionAsync(ClosedDayModel day, string vAction, CancellationToken ct = default);
}
