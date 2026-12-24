using FluentAssertions;
using Moq;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Application.Features.Books.Commands.BulkUploadBooks;
using XlibraryPro.Application.Features.Books.DTOs;
using XlibraryPro.Domain.Interfaces;

namespace XlibraryPro.Tests.Books.Commands;

/// <summary>Errors returned by a bulk upload never carry exception text.</summary>
public class BulkUploadBooksHandlerTests
{
    private readonly Mock<IBookFileParser> _parser = new();
    private readonly Mock<IBookRepository> _books = new();
    private readonly Mock<IBulkBookLookupService> _lookup = new();

    private Task<BulkUploadResultDto> Upload()
        => new BulkUploadBooksHandler(_parser.Object, _books.Object, _lookup.Object)
            .Handle(new BulkUploadBooksCommand(Stream.Null, "books.csv"), default);

    [Fact]
    public async Task AFileThatCannotBeRead_GivesAGenericMessage()
    {
        _parser.Setup(p => p.ParseAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret detail"));

        var result = await Upload();

        result.Failed.Should().Be(1);
        result.Errors.Single().Reason.Should().Be(BulkUploadBooksHandler.ParseFailed);
    }

    [Fact]
    public async Task ARowThatFails_GivesAGenericMessage_AndTheOthersAreReported()
    {
        _parser.Setup(p => p.ParseAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([
                new BookUploadRowDto { RowNumber = 2, Title = "Broken" },
                new BookUploadRowDto { RowNumber = 3, Title = " " },
            ]);
        _lookup.Setup(l => l.GetOrCreateLanguageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret detail"));

        var result = await Upload();

        result.Failed.Should().Be(2);
        result.Errors.Select(e => e.Reason).Should()
            .Equal(BulkUploadBooksHandler.RowFailed, "Title is required.");
    }
}
