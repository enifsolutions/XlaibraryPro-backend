using MediatR;
using XlibraryPro.Application.Features.BookCopies.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Application.Features.BookCopies.Queries;

public record GetAllBookCopiesQuery : IRequest<IEnumerable<BookCopyDto>>;

public record GetCopiesByBookQuery(long BookId) : IRequest<IEnumerable<BookCopyDto>>;

public record GetBookCopyByIdQuery(long Id) : IRequest<BookCopyDto?>;

public record GetBookCopyByBarcodeQuery(string? Barcode) : IRequest<BookCopyDto?>;

public class GetAllBookCopiesHandler(IBookCopyRepository repo)
    : IRequestHandler<GetAllBookCopiesQuery, IEnumerable<BookCopyDto>>
{
    public async Task<IEnumerable<BookCopyDto>> Handle(GetAllBookCopiesQuery request, CancellationToken ct)
        => (await repo.GetAllAsync(ct)).Select(BookCopyDto.From);
}

public class GetCopiesByBookHandler(IBookCopyRepository repo)
    : IRequestHandler<GetCopiesByBookQuery, IEnumerable<BookCopyDto>>
{
    public async Task<IEnumerable<BookCopyDto>> Handle(GetCopiesByBookQuery request, CancellationToken ct)
        => (await repo.GetByBookIdAsync(request.BookId, ct)).Select(BookCopyDto.From);
}

public class GetBookCopyByIdHandler(IBookCopyRepository repo)
    : IRequestHandler<GetBookCopyByIdQuery, BookCopyDto?>
{
    public async Task<BookCopyDto?> Handle(GetBookCopyByIdQuery request, CancellationToken ct)
    {
        var copy = await repo.GetByIdAsync(request.Id, ct);
        return copy is null ? null : BookCopyDto.From(copy);
    }
}

/// <summary>A withdrawn copy, or a copy of a removed book, is not found.</summary>
public class GetBookCopyByBarcodeHandler(IBookCopyRepository repo)
    : IRequestHandler<GetBookCopyByBarcodeQuery, BookCopyDto?>
{
    public async Task<BookCopyDto?> Handle(GetBookCopyByBarcodeQuery request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Barcode)) return null;

        var copy = await repo.GetByBarcodeAsync(request.Barcode.Trim(), ct);
        return copy is { IsActive: true, BookIsActive: true } ? BookCopyDto.From(copy) : null;
    }
}
