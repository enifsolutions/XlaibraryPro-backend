using FluentAssertions;
using XlibraryPro.Application.Features.MasterData.Author.Commands.ActionAuthor;

namespace XlibraryPro.Tests.MasterData.Author;

public class ActionAuthorValidatorTests
{
    private readonly ActionAuthorValidator _sut = new();

    private static ActionAuthorCommand Command(string first = "Arthur", string last = "Clarke",
        DateOnly? birth = null, DateOnly? death = null)
        => new(0, "ADD", first, null, last, birth, death, null);

    [Fact]
    public async Task Validate_ValidCommand_Passes()
    {
        var result = await _sut.ValidateAsync(Command(birth: new DateOnly(1917, 12, 16), death: new DateOnly(2008, 3, 19)));
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_EmptyFirstName_Fails()
    {
        var result = await _sut.ValidateAsync(Command(first: ""));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_EmptyLastName_Fails()
    {
        var result = await _sut.ValidateAsync(Command(last: ""));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_FirstNameTooLong_Fails()
    {
        var result = await _sut.ValidateAsync(Command(first: new string('x', 101)));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_DeathBeforeBirth_Fails()
    {
        var result = await _sut.ValidateAsync(Command(birth: new DateOnly(2000, 1, 1), death: new DateOnly(1999, 1, 1)));
        result.IsValid.Should().BeFalse();
    }
}
