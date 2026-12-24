using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using XlibraryPro.Application;
using XlibraryPro.Application.Features.MasterData.Language.Commands.ActionLanguage;
using XlibraryPro.Domain.Interfaces.IMasterData;

namespace XlibraryPro.Tests.MasterData;

/// <summary>Sends commands through the real MediatR registration.</summary>
public class MasterDataValidationBehaviourTests
{
    private readonly Mock<ILanguageRepository> _repo = new();

    private async Task<int> SendAsync(ActionLanguageCommand command)
    {
        _repo.Setup(r => r.ActionAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        var services = new ServiceCollection().AddLogging().AddApplication().AddSingleton(_repo.Object);
        await using var provider = services.BuildServiceProvider();
        return await provider.GetRequiredService<IMediator>().Send(command);
    }

    [Theory]
    [InlineData("", "ADD")]
    [InlineData("   ", "ADD")]
    [InlineData("English", "DELETE")]
    public async Task InvalidCommand_Returns99AndWritesNothing(string language, string action)
    {
        (await SendAsync(new ActionLanguageCommand(0, action, language))).Should().Be(99);

        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ValidCommand_ReachesTheRepository()
    {
        (await SendAsync(new ActionLanguageCommand(0, "ADD", "English"))).Should().Be(1);

        _repo.Verify(r => r.ActionAsync(0, "English", "ADD", It.IsAny<CancellationToken>()), Times.Once);
    }
}
