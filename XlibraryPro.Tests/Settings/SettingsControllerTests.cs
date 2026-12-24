using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Moq;
using XlibraryPro.API.Controllers;
using XlibraryPro.Application.Features.Settings.Commands.ActionClosedDay;
using XlibraryPro.Application.Features.Settings.Commands.ActionLoanSetting;

namespace XlibraryPro.Tests.Settings;

public class SettingsControllerTests
{
    private readonly Mock<IMediator> _mediator = new();

    private SettingsController Controller => new(_mediator.Object);

    [Fact]
    public async Task UpdateLoanSettings_SetsTheActionAndReturnsNoContent()
    {
        _mediator.Setup(m => m.Send(It.Is<ActionLoanSettingCommand>(c => c.VAction == "UPDATE"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActionLoanSettingResult(1));

        var response = await Controller.UpdateLoanSettings(new ActionLoanSettingCommand { VAction = "ADD" }, default);

        response.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task CreateClosedDay_ReturnsTheNewId()
    {
        _mediator.Setup(m => m.Send(
                It.Is<ActionClosedDayCommand>(c => c.VAction == "ADD" && c.Id == 0), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActionClosedDayResult(1, 42));

        var response = await Controller.CreateClosedDay(new ActionClosedDayCommand { Id = 7, VAction = "DELETE" }, default);

        response.Should().BeOfType<CreatedAtActionResult>().Which.Value.Should().Be(42L);
    }

    [Fact]
    public async Task DeleteClosedDay_SendsDeleteForTheRouteId()
    {
        _mediator.Setup(m => m.Send(
                It.Is<ActionClosedDayCommand>(c => c.VAction == "DELETE" && c.Id == 5), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActionClosedDayResult(1, 5));

        (await Controller.DeleteClosedDay(5, default)).Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task UpdateClosedDay_RefusedByTheDatabase_IsBadRequest()
    {
        _mediator.Setup(m => m.Send(It.IsAny<ActionClosedDayCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ActionClosedDayResult(99, 5));

        (await Controller.UpdateClosedDay(5, new ActionClosedDayCommand(), default))
            .Should().BeOfType<BadRequestObjectResult>();
    }
}
