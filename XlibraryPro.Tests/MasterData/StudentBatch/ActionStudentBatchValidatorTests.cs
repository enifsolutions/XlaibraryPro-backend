using FluentAssertions;
using XlibraryPro.Application.Features.MasterData.StudentBatch.Commands.ActionStudentBatch;

namespace XlibraryPro.Tests.MasterData.StudentBatch;

public class ActionStudentBatchValidatorTests
{
    private readonly ActionStudentBatchValidator _sut = new();

    private static ActionStudentBatchCommand Command(string name = "Grade 6", int year = 2025, long colourId = 1, int maxBooks = 5)
        => new(0, "ADD", name, year, colourId, maxBooks);

    [Fact]
    public async Task Validate_ValidCommand_Passes()
    {
        var result = await _sut.ValidateAsync(Command());
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public async Task Validate_EmptyBatchName_Fails()
    {
        var result = await _sut.ValidateAsync(Command(name: ""));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_ZeroSchoolYear_Fails()
    {
        var result = await _sut.ValidateAsync(Command(year: 0));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_ZeroColourCodeId_Fails()
    {
        var result = await _sut.ValidateAsync(Command(colourId: 0));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_ZeroMaxBooks_Fails()
    {
        var result = await _sut.ValidateAsync(Command(maxBooks: 0));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public async Task Validate_MaxBooksOver50_Fails()
    {
        var result = await _sut.ValidateAsync(Command(maxBooks: 51));
        result.IsValid.Should().BeFalse();
    }
}
