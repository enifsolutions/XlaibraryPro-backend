namespace XlibraryPro.Domain.Models.Fines;

public class FineModel
{
    public long FineId { get; set; }
    public long LoanId { get; set; }
    public long EntranceId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string BookTitle { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public int? DaysOverdue { get; set; }
    public decimal? RatePerDay { get; set; }
    public decimal FineAmount { get; set; }
    public decimal AmountPaid { get; set; }
    public DateOnly? PaymentDate { get; set; }
    public long? ReceiptNumber { get; set; }
    public string FineStatus { get; set; } = string.Empty;
    public string? WaiveReason { get; set; }
    public DateOnly? WaivedDate { get; set; }
    public string? Notes { get; set; }
}

/// <summary>Input of sp_action_fine. <see cref="Now"/> is the library's local time.</summary>
public record FineWriteModel(long FineId, DateTime Now, string? WaiveReason, string? Notes);

/// <summary><see cref="Reason"/> is a code that says why the routine refused.</summary>
public record FineActionOutcome(int VOut, string? Reason);
