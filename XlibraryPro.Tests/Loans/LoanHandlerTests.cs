using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using XlibraryPro.API.Controllers;
using XlibraryPro.Application.Features.Loans.Commands.ActionLoan;
using XlibraryPro.Application.Features.Loans.DTOs;
using XlibraryPro.Application.Features.Loans.Queries;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Loans;

namespace XlibraryPro.Tests.Loans;

/// <summary>A clock that always says the same thing, five and a half hours ahead of UTC.</summary>
internal sealed class FixedClock(DateTime utc) : TimeProvider
{
    private static readonly TimeZoneInfo Zone =
        TimeZoneInfo.CreateCustomTimeZone("library", new TimeSpan(5, 30, 0), "library", "library");

    public override TimeZoneInfo LocalTimeZone => Zone;
    public override DateTimeOffset GetUtcNow() => new(utc, TimeSpan.Zero);
}

public class LoanHandlerTests
{
    // 20:00 UTC on 9 March is already 10 March in the library.
    private static readonly FixedClock Clock = new(new DateTime(2026, 3, 9, 20, 0, 0, DateTimeKind.Utc));
    private static readonly DateOnly Today = new(2026, 3, 10);

    private readonly Mock<ILoanRepository> _repo = new();

    private ActionLoanHandler Handler => new(_repo.Object, new ActionLoanValidator(), Clock);

    private void Answers(int vOut, long loanId, string? reason)
        => _repo.Setup(r => r.ActionAsync(It.IsAny<LoanWriteModel>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoanActionOutcome(vOut, loanId, reason));

    [Fact]
    public async Task Issue_PassesTheLibraryTimeAndTheTrimmedBarcode()
    {
        Answers(1, 7, null);

        var result = await Handler.Handle(
            new ActionLoanCommand { VAction = "ISSUE", EntranceId = 5, Barcode = " BC1 ", Notes = "n" }, default);

        result.Should().Be(new ActionLoanResult(1, 7));
        _repo.Verify(r => r.ActionAsync(
            new LoanWriteModel(0, 5, "BC1", new DateTime(2026, 3, 10, 1, 30, 0), "n"), "ISSUE",
            It.IsAny<CancellationToken>()));
    }

    [Theory]
    [InlineData("ISSUE", 0, 0, "BC1", "EntranceId")]
    [InlineData("ISSUE", 0, 5, " ", "Barcode")]
    [InlineData("RETURN", 0, 0, null, "Barcode")]
    [InlineData("RENEW", 0, 0, null, "Id")]
    [InlineData("DELETE", 1, 0, null, "VAction")]
    public async Task BadInput_IsRefusedWithoutTouchingTheDatabase(
        string action, long id, long member, string? barcode, string field)
    {
        var result = await Handler.Handle(
            new ActionLoanCommand { VAction = action, Id = id, EntranceId = member, Barcode = barcode }, default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainKey(field);
        _repo.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("LIMIT", "EntranceId", "most books")]
    [InlineData("ON_LOAN", "Barcode", "already on loan")]
    [InlineData("OVERDUE", "Id", "overdue")]
    [InlineData("NO_RENEWALS", "Id", "no renewals left")]
    [InlineData("FAILED", "Loan", "could not be saved")]
    [InlineData(null, "Loan", "could not be saved")]
    public async Task Refusal_SaysWhy(string? reason, string field, string message)
    {
        Answers(99, 0, reason);

        var result = await Handler.Handle(new ActionLoanCommand { VAction = "RENEW", Id = 3 }, default);

        result.Succeeded.Should().BeFalse();
        result.Errors![field].Single().Should().Contain(message);
    }

    [Fact]
    public async Task OverdueList_AsksForTheLibraryDate()
    {
        _repo.Setup(r => r.GetPageAsync(Today, "overdue", "ann", 2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoanPage(
                [new LoanModel { LoanId = 1, MemberPhone = "077", IsOverdue = true, DaysOverdue = 2 }], 11));

        var result = await new GetLoansHandler(_repo.Object, Clock)
            .Handle(new GetLoansQuery("overdue", "ann", 2, 10, IncludePhone: true), default);

        result.Total.Should().Be(11);
        result.Items.Single().Should().Match<LoanDto>(l => l.LoanId == 1 && l.MemberPhone == "077" && l.DaysOverdue == 2);
    }

    // D-51: /api/loans?status=overdue is the all-loans list and carries no phone number.
    [Fact]
    public async Task AllLoansList_CarriesNoPhone_EvenWhenFilteredToOverdue()
    {
        _repo.Setup(r => r.GetPageAsync(Today, "overdue", null, 1, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoanPage([new LoanModel { LoanId = 1, MemberPhone = "077" }], 1));

        var result = await new GetLoansHandler(_repo.Object, Clock).Handle(new GetLoansQuery("overdue"), default);

        result.Items.Single().MemberPhone.Should().BeNull();
    }

    [Fact]
    public async Task Controller_OnlyTheOverdueListAsksForPhones()
    {
        var mediator = new Mock<IMediator>();
        var sent = new List<GetLoansQuery>();
        mediator.Setup(m => m.Send(It.IsAny<GetLoansQuery>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<LoanListDto>, CancellationToken>((query, _) => sent.Add((GetLoansQuery)query))
            .ReturnsAsync(new LoanListDto([], 0));
        var controller = new LoansController(mediator.Object);

        await controller.GetAll(default, "overdue");
        await controller.GetOverdue(default);

        sent.Select(q => (q.Status, q.IncludePhone)).Should().Equal(("overdue", false), ("overdue", true));
    }

    [Theory]
    [InlineData(0, 0, 1, 1)]
    [InlineData(-4, 5000, 1, 100)]
    public async Task List_KeepsThePageAndItsSizeInRange(int page, int size, int expectedPage, int expectedSize)
    {
        _repo.Setup(r => r.GetPageAsync(Today, null, null, expectedPage, expectedSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoanPage([], 0));

        await new GetLoansHandler(_repo.Object, Clock).Handle(new GetLoansQuery(Page: page, PageSize: size), default);

        _repo.VerifyAll();
    }

    [Theory]
    [InlineData(" Active ", "active")]
    [InlineData("", null)]
    [InlineData("returned", "returned")]
    public async Task Controller_ListIsAPlainArrayWithTheTotalInAHeader(string status, string? wanted)
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(new GetLoansQuery(wanted, "x", 3, 10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoanListDto([], 42));
        var controller = new LoansController(mediator.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() },
        };

        var result = await controller.GetAll(default, status, "x", 3, 10);

        result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeAssignableTo<IReadOnlyList<LoanDto>>();
        controller.Response.Headers[LoansController.TotalHeader].ToString().Should().Be("42");
    }

    [Fact]
    public async Task Controller_UnknownStatusIsRefused()
    {
        var mediator = new Mock<IMediator>();

        var result = await new LoansController(mediator.Object).GetAll(default, "lost");

        result.Should().BeOfType<BadRequestObjectResult>();
        mediator.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Controller_RefusalIsAValidationProblem()
    {
        var mediator = new Mock<IMediator>();
        mediator.Setup(m => m.Send(It.IsAny<ActionLoanCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActionLoanResult(99, 0,
                new Dictionary<string, string[]> { ["Barcode"] = ["This copy is already on loan"] }));

        var result = await new LoansController(mediator.Object)
            .Issue(new ActionLoanCommand { EntranceId = 1, Barcode = "BC1" }, default);

        var problem = result.Should().BeOfType<ObjectResult>().Subject.Value
            .Should().BeOfType<ValidationProblemDetails>().Subject;
        problem.Errors.Should().ContainKey("Barcode");
    }

    [Fact]
    public async Task Controller_ReturnOfLoanZeroIsNotAReturnByBarcode()
    {
        var mediator = new Mock<IMediator>();

        var result = await new LoansController(mediator.Object).Return(0, default);

        result.Should().BeOfType<NotFoundResult>();
        mediator.VerifyNoOtherCalls();
    }
}
