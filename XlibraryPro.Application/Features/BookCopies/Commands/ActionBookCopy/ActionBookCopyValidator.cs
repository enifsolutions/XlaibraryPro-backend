using FluentValidation;
using XlibraryPro.Domain.Enums;

namespace XlibraryPro.Application.Features.BookCopies.Commands.ActionBookCopy;

/// <summary>Lengths match the tblbook_copies columns. Messages never repeat the submitted value.</summary>
public class ActionBookCopyValidator : AbstractValidator<ActionBookCopyCommand>
{
    public ActionBookCopyValidator()
    {
        RuleFor(x => x.VAction).NotEmpty().Must(v => v is "ADD" or "UPDATE" or "DELETE")
            .WithMessage("VAction must be ADD, UPDATE or DELETE");
        RuleFor(x => x.Id).GreaterThan(0).When(x => x.VAction is "UPDATE" or "DELETE");

        When(x => x.VAction is "ADD", () =>
        {
            RuleFor(x => x.BookId).GreaterThan(0);
            RuleFor(x => x.Barcode).NotEmpty();
        });

        When(x => x.VAction is "ADD" or "UPDATE", () =>
        {
            RuleFor(x => x.Barcode).MaximumLength(100)
                .Must(b => b is null || !b.Trim().Any(char.IsControl))
                .WithMessage("Barcode contains characters that cannot be used");
            RuleFor(x => x.BookStatusId).GreaterThan(0);
            RuleFor(x => x.ShelfTypeId).GreaterThan(0).When(x => x.ShelfTypeId.HasValue);
            RuleFor(x => x.ShelfLocation).MaximumLength(100);
            RuleFor(x => x.Condition)
                .Must(c => c is not null && Enum.GetNames<BookCondition>().Contains(c))
                .WithMessage($"Condition must be one of {string.Join(", ", Enum.GetNames<BookCondition>())}");
            RuleFor(x => x.AcquisitionDate)
                .Must(d => d <= DateOnly.FromDateTime(DateTime.Now))
                .When(x => x.AcquisitionDate.HasValue)
                .WithMessage("Acquisition date cannot be in the future");
            RuleFor(x => x.PurchasePrice).InclusiveBetween(0m, 99_999_999.99m).When(x => x.PurchasePrice.HasValue);
        });
    }
}
