using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using XlibraryPro.API.Controllers;
using XlibraryPro.Application.Features.Members.Commands.ActionMember;

namespace XlibraryPro.Tests.Members;

public class MembersControllerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private ActionMemberCommand? _sent;

    private MembersController Controller => new(_mediator.Object);

    public MembersControllerTests()
    {
        _mediator.Setup(m => m.Send(It.IsAny<ActionMemberCommand>(), It.IsAny<CancellationToken>()))
            .Callback<IRequest<ActionMemberResult>, CancellationToken>((command, _) => _sent = (ActionMemberCommand)command)
            .ReturnsAsync(new ActionMemberResult(1, 42));
    }

    private static ActionMemberCommand Body => new() { Id = 999, VAction = "OTHER", FirstName = "Ashan" };

    [Fact]
    public async Task Post_ForcesIdZeroAndAdd()
    {
        var response = await Controller.Create(Body, default);

        _sent.Should().Be(Body with { Id = 0, VAction = "ADD" });
        response.Should().BeOfType<CreatedAtActionResult>().Which.Value.Should().Be(42L);
    }

    [Fact]
    public async Task Put_TakesTheRouteIdAndUpdate()
    {
        var response = await Controller.Update(7, Body, default);

        _sent.Should().Be(Body with { Id = 7, VAction = "UPDATE" });
        response.Should().BeOfType<NoContentResult>();
    }
}
