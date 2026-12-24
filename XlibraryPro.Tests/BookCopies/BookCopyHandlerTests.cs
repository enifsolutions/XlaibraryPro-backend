using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using XlibraryPro.API.Controllers;
using XlibraryPro.Application.Features.BookCopies.Commands.ActionBookCopy;
using XlibraryPro.Application.Features.BookCopies.Queries;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Interfaces.IMasterData;
using XlibraryPro.Domain.Models.BookCopies;
using XlibraryPro.Domain.Models.MasterData;

namespace XlibraryPro.Tests.BookCopies;

public class BookCopyHandlerTests
{
    private const long Available = 1, Issued = 2, Damaged = 3;

    private readonly Mock<IBookCopyRepository> _copies = new();
    private readonly Mock<IBookRepository> _books = new();
    private readonly Mock<IBookStatusRepository> _statuses = new();
    private BookCopyWriteModel? _written;

    public BookCopyHandlerTests()
    {
        _books.Setup(b => b.ExistsAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _statuses.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new BookStatusModel { BookStatusId = Available, BookStatus = "Available" },
            new BookStatusModel { BookStatusId = Issued, BookStatus = "Issued" },
            new BookStatusModel { BookStatusId = Damaged, BookStatus = "Damaged" },
        ]);
        _copies.Setup(c => c.ActionAsync(It.IsAny<BookCopyWriteModel>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Callback<BookCopyWriteModel, string, CancellationToken>((copy, _, _) => _written = copy)
            .ReturnsAsync(new BookCopyActionOutcome(1, 70));
    }

    private Task<ActionBookCopyResult> Handle(ActionBookCopyCommand cmd) =>
        new ActionBookCopyHandler(_copies.Object, _books.Object, _statuses.Object, new ActionBookCopyValidator())
            .Handle(cmd, default);

    private static ActionBookCopyCommand Add => new()
    {
        VAction = "ADD", BookId = 5, Barcode = "  BC-1  ", BookStatusId = Available, Condition = "Good",
        ShelfLocation = "  ", Notes = " first "
    };

    private static ActionBookCopyCommand Change => new()
    {
        VAction = "UPDATE", Id = 70, BookStatusId = Damaged, Condition = "Poor"
    };

    private void Existing(long status = Available, bool onLoan = false, string barcode = "BC-1") =>
        _copies.Setup(c => c.GetByIdAsync(70, It.IsAny<CancellationToken>())).ReturnsAsync(new BookCopyModel
        {
            BookCopiesId = 70, BookId = 5, Barcode = barcode, BookStatusId = status,
            HasOpenLoan = onLoan, IsActive = true, BookIsActive = true
        });

    private void NothingWritten(ActionBookCopyResult result, string field)
    {
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainKey(field);
        _written.Should().BeNull();
    }

    [Fact]
    public async Task Add_TrimsValuesAndReturnsTheNewId()
    {
        var result = await Handle(Add);

        result.Should().Be(new ActionBookCopyResult(1, 70));
        _written.Should().Be(new BookCopyWriteModel(0, 5, "BC-1", Available, Condition: "Good", Notes: "first"));
    }

    [Theory]
    [InlineData("Barcode")]
    [InlineData("BookId")]
    [InlineData("BookStatusId")]
    [InlineData("Condition")]
    [InlineData("PurchasePrice")]
    [InlineData("AcquisitionDate")]
    public async Task Add_RefusesInvalidInput(string field)
    {
        var cmd = field switch
        {
            "Barcode"       => Add with { Barcode = "  " },
            "BookId"        => Add with { BookId = 0 },
            "BookStatusId"  => Add with { BookStatusId = 0 },
            "Condition"     => Add with { Condition = "Mint" },
            "PurchasePrice" => Add with { PurchasePrice = -1 },
            _               => Add with { AcquisitionDate = DateOnly.FromDateTime(DateTime.Now).AddDays(1) },
        };

        NothingWritten(await Handle(cmd), field);
    }

    [Fact]
    public async Task Add_RefusesABarcodeInUse()
    {
        _copies.Setup(c => c.GetByBarcodeAsync("BC-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookCopyModel { BookCopiesId = 9 });

        NothingWritten(await Handle(Add), "Barcode");
    }

    [Fact]
    public async Task Add_RefusesARemovedBook() => NothingWritten(await Handle(Add with { BookId = 6 }), "BookId");

    [Fact]
    public async Task Add_RefusesIssuedByHand()
        => NothingWritten(await Handle(Add with { BookStatusId = Issued }), "BookStatusId");

    [Fact]
    public async Task Add_RefusesAnUnknownStatus()
        => NothingWritten(await Handle(Add with { BookStatusId = 99 }), "BookStatusId");

    [Fact]
    public async Task Update_KeepsBookAndBarcode()
    {
        Existing();

        (await Handle(Change)).Succeeded.Should().BeTrue();

        _written.Should().Be(new BookCopyWriteModel(70, 5, "BC-1", Damaged, Condition: "Poor"));
    }

    [Fact]
    public async Task Update_AcceptsABarcodeStoredWithSpaces()
    {
        Existing(barcode: " BC-1 ");

        (await Handle(Change with { Barcode = "BC-1" })).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Update_RefusesANewBarcode()
    {
        Existing();
        NothingWritten(await Handle(Change with { Barcode = "BC-2" }), "Barcode");
    }

    [Fact]
    public async Task Update_RefusesAnotherBook()
    {
        Existing();
        NothingWritten(await Handle(Change with { BookId = 6 }), "BookId");
    }

    [Fact]
    public async Task Update_RefusesIssuedByHand()
    {
        Existing();
        NothingWritten(await Handle(Change with { BookStatusId = Issued }), "BookStatusId");
    }

    [Fact]
    public async Task Update_RefusesAStatusChangeWhileOnLoan()
    {
        Existing(Issued, onLoan: true);
        NothingWritten(await Handle(Change), "BookStatusId");
    }

    [Fact]
    public async Task Update_AllowsOtherChangesWhileOnLoan()
    {
        Existing(Issued, onLoan: true);
        (await Handle(Change with { BookStatusId = Issued })).Succeeded.Should().BeTrue();
    }

    [Fact]
    public async Task Update_RefusesAnUnknownCopy() => NothingWritten(await Handle(Change), "Id");

    [Fact]
    public async Task Delete_WithdrawsTheCopy()
    {
        Existing();

        (await Handle(new ActionBookCopyCommand { VAction = "DELETE", Id = 70 })).Succeeded.Should().BeTrue();

        _written.Should().Be(new BookCopyWriteModel(70));
    }

    [Fact]
    public async Task Delete_RefusesACopyOnLoan()
    {
        Existing(Issued, onLoan: true);
        NothingWritten(await Handle(new ActionBookCopyCommand { VAction = "DELETE", Id = 70 }), "Id");
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    public async Task BarcodeLookup_HidesWithdrawnCopiesAndRemovedBooks(bool active, bool bookActive, bool found)
    {
        _copies.Setup(c => c.GetByBarcodeAsync("BC-1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BookCopyModel { BookCopiesId = 70, IsActive = active, BookIsActive = bookActive });

        var copy = await new GetBookCopyByBarcodeHandler(_copies.Object)
            .Handle(new GetBookCopyByBarcodeQuery(" BC-1 "), default);

        (copy is not null).Should().Be(found);
    }

    [Fact]
    public async Task Controller_SetsIdAndActionFromTheRoute()
    {
        var mediator = new Mock<IMediator>();
        var sent = new List<ActionBookCopyCommand>();
        mediator.Setup(m => m.Send(It.IsAny<ActionBookCopyCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ActionBookCopyResult>, CancellationToken>((c, _) => sent.Add((ActionBookCopyCommand)c))
            .ReturnsAsync(new ActionBookCopyResult(1, 42));
        var controller = new BookCopiesController(mediator.Object);
        var body = new ActionBookCopyCommand { Id = 999, VAction = "OTHER", Barcode = "BC-1" };

        var created = await controller.Create(body, default);
        (await controller.Update(7, body, default)).Should().BeOfType<NoContentResult>();
        (await controller.Delete(8, default)).Should().BeOfType<NoContentResult>();

        created.Should().BeOfType<CreatedAtActionResult>().Which.Value.Should().Be(42L);
        sent.Should().Equal(
            body with { Id = 0, VAction = "ADD" },
            body with { Id = 7, VAction = "UPDATE" },
            new ActionBookCopyCommand { Id = 8, VAction = "DELETE" });
    }
}
