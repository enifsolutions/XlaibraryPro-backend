using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using XlibraryPro.API.Controllers;
using XlibraryPro.Application.Features.Fines.Commands.ActionFine;
using XlibraryPro.Application.Features.Fines.DTOs;
using XlibraryPro.Application.Features.Fines.Queries;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Fines;
using XlibraryPro.Tests.Loans;

namespace XlibraryPro.Tests.Fines;

public class FineHandlerTests
{
    // 20:00 UTC on 9 March is already 10 March in the library.
    private static readonly FixedClock Clock = new(new DateTime(2026, 3, 9, 20, 0, 0, DateTimeKind.Utc));
    private static readonly DateTime Now = new(2026, 3, 10, 1, 30, 0);

    private readonly Mock<IFineRepository> _repo = new();

    private ActionFineHandler Handler => new(_repo.Object, new ActionFineValidator(), Clock);

    private void Answers(int vOut, string? reason)
        => _repo.Setup(r => r.ActionAsync(It.IsAny<FineWriteModel>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FineActionOutcome(vOut, reason));

    [Fact]
    public async Task Pay_PassesTheLibraryTimeAndNoWaiveReason()
    {
        Answers(1, null);

        var result = await Handler.Handle(
            new ActionFineCommand { VAction = "PAY", Id = 4, Notes = "cash", Reason = "ignored" }, default);

        result.Should().Be(new ActionFineResult(1, 4));
        _repo.Verify(r => r.ActionAsync(new FineWriteModel(4, Now, null, "cash"), "PAY", It.IsAny<CancellationToken>()));
    }

    [Fact]
    public async Task Waive_PassesTheTrimmedReason()
    {
        Answers(1, null);

        await Handler.Handle(new ActionFineCommand { VAction = "WAIVE", Id = 4, Reason = "  first offence " }, default);

        _repo.Verify(r => r.ActionAsync(
            new FineWriteModel(4, Now, "first offence", null), "WAIVE", It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("WAIVE", 4, null, "Reason")]
    [InlineData("WAIVE", 4, "   ", "Reason")]
    [InlineData("PAY", 0, null, "Id")]
    [InlineData("REFUND", 4, null, "VAction")]
    public async Task BadInput_IsRefusedWithoutTouchingTheDatabase(string action, long id, string? reason, string field)
    {
        var result = await Handler.Handle(new ActionFineCommand { VAction = action, Id = id, Reason = reason }, default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainKey(field);
        _repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("NO_FINE", "Id", "does not exist")]
    [InlineData("ALREADY_PAID", "Id", "already been paid")]
    [InlineData("WAIVED", "Id", "been waived")]
    [InlineData("FAILED", "Fine", "could not be saved")]
    [InlineData(null, "Fine", "could not be saved")]
    public async Task Refusal_SaysWhy(string? reason, string field, string message)
    {
        Answers(99, reason);

        var result = await Handler.Handle(new ActionFineCommand { VAction = "PAY", Id = 3 }, default);

        result.Succeeded.Should().BeFalse();
        result.Errors![field].Single().Should().Contain(message);
    }

    [Fact]
    public async Task List_MapsTheStoredFigures()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(
            [new FineModel { FineId = 1, DaysOverdue = 3, RatePerDay = 50, FineAmount = 150, ReceiptNumber = 9, FineStatus = "Paid" }]);

        var result = await new GetAllFinesHandler(_repo.Object).Handle(new(), default);

        result.Single().Should().Match<FineDto>(f =>
            f.DaysOverdue == 3 && f.RatePerDay == 50 && f.FineAmount == 150 && f.ReceiptNumber == 9 && f.FineStatus == "Paid");
    }

    [Fact]
    public async Task Controller_TakesTheActionAndIdFromTheRoute()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<ActionFineCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActionFineResult(99, 4,
                new Dictionary<string, string[]> { ["Id"] = ["This fine has already been paid"] }));

        var result = await new FinesController(mediator.Object)
            .Pay(4, new ActionFineCommand { Id = 8, VAction = "WAIVE", Notes = "n" }, default);

        mediator.Verify(m => m.Send(
            new ActionFineCommand { Id = 4, Notes = "n", VAction = "PAY" }, It.IsAny<CancellationToken>()));
        result.Should().BeOfType<ObjectResult>().Subject.Value
            .Should().BeOfType<ValidationProblemDetails>().Subject.Errors.Should().ContainKey("Id");
    }

    [Fact]
    public async Task Controller_UnknownFineIsNotFound()
    {
        var mediator = new Mock<IMediator>();

        var result = await new FinesController(mediator.Object).GetByLoan(1, default);

        result.Should().BeOfType<NotFoundResult>();
    }
}
