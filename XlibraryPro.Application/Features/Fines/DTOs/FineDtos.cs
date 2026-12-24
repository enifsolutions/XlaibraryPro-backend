using XlibraryPro.Domain.Models.Fines;

namespace XlibraryPro.Application.Features.Fines.DTOs;

/// <summary><see cref="FineStatus"/> is Pending, Paid or Waived.</summary>
public record FineDto(
    long FineId,
    long LoanId,
    long EntranceId,
    string MemberName,
    string? Barcode,
    string BookTitle,
    DateOnly DueDate,
    DateOnly? ReturnDate,
    int? DaysOverdue,
    decimal? RatePerDay,
    decimal FineAmount,
    decimal AmountPaid,
    DateOnly? PaymentDate,
    long? ReceiptNumber,
    string FineStatus,
    string? WaiveReason,
    DateOnly? WaivedDate,
    string? Notes)
{
    public static FineDto From(FineModel f) => new(
        f.FineId, f.LoanId, f.EntranceId, f.MemberName, f.Barcode, f.BookTitle, f.DueDate, f.ReturnDate,
        f.DaysOverdue, f.RatePerDay, f.FineAmount, f.AmountPaid, f.PaymentDate, f.ReceiptNumber,
        f.FineStatus, f.WaiveReason, f.WaivedDate, f.Notes);
}
