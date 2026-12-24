using FluentAssertions;
using Moq;
using XlibraryPro.Application.Features.Members.Commands.ActionMember;
using XlibraryPro.Application.Features.Members.DTOs;
using XlibraryPro.Application.Features.Members.Queries.GetAllMembers;
using XlibraryPro.Application.Features.Members.Queries.GetMemberById;
using XlibraryPro.Application.Features.Members.Queries.SearchMembers;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Members;

namespace XlibraryPro.Tests.Members;

public class MemberHandlerTests
{
    private readonly Mock<IMemberRepository> _repo = new();

    private ActionMemberHandler Handler => new(_repo.Object, new ActionMemberValidator());

    private static ActionMemberCommand Valid => new()
    {
        FirstName = " Ashan ", LastName = "Perera", MiddleName = "  ", MemberStatusId = 1, VAction = "ADD"
    };

    [Fact]
    public async Task Action_ValidMember_TrimsAndSaves()
    {
        MemberWriteModel? saved = null;
        _repo.Setup(r => r.ActionAsync(0, It.IsAny<MemberWriteModel>(), "ADD", It.IsAny<CancellationToken>()))
            .Callback<long, MemberWriteModel, string, CancellationToken>((_, member, _, _) => saved = member)
            .ReturnsAsync(new MemberActionOutcome(1, 42));

        var result = await Handler.Handle(Valid, default);

        result.Succeeded.Should().BeTrue();
        result.EntranceId.Should().Be(42);
        saved!.FirstName.Should().Be("Ashan");
        saved.MiddleName.Should().BeNull();
    }

    [Fact]
    public async Task Action_EveryField_IsTrimmedAndPassedToItsOwnColumn()
    {
        MemberWriteModel? saved = null;
        _repo.Setup(r => r.ActionAsync(5, It.IsAny<MemberWriteModel>(), "UPDATE", It.IsAny<CancellationToken>()))
            .Callback<long, MemberWriteModel, string, CancellationToken>((_, member, _, _) => saved = member)
            .ReturnsAsync(new MemberActionOutcome(1, 5));
        var command = new ActionMemberCommand
        {
            Id = 5, VAction = "UPDATE",
            FirstName = " First ", MiddleName = " Middle ", LastName = " Last ",
            DateOfBirth = new DateOnly(2010, 1, 2), Gender = " Female ",
            Email = " member@example.test ", Address = " 1 Test Road ",
            PhonePrimary = " 0110000001 ", PhoneSecondary = " 0110000002 ",
            MemberStatusId = 3, StudentBatchId = 4,
            MembershipDate = new DateOnly(2026, 2, 3), MembershipFee = 250.50m,
            Notes = " Some notes "
        };

        await Handler.Handle(command, default);

        saved.Should().Be(new MemberWriteModel(
            "First", "Middle", "Last", new DateOnly(2010, 1, 2), "Female",
            "member@example.test", "1 Test Road", "0110000001", "0110000002",
            3, 4, new DateOnly(2026, 2, 3), 250.50m, "Some notes"));
    }

    [Fact]
    public async Task Action_InvalidMember_WritesNothing()
    {
        var result = await Handler.Handle(Valid with { LastName = "", Email = "not-an-email" }, default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainKeys("LastName", "Email");
        string.Join(" ", result.Errors!.Values.SelectMany(v => v)).Should().NotContain("not-an-email");
        _repo.VerifyNoOtherCalls();
    }

    public static IEnumerable<object[]> InvalidCommands =>
    [
        [Valid with { FirstName = "   " }, "FirstName"],
        [Valid with { FirstName = new string('a', 101) }, "FirstName"],
        [Valid with { MemberStatusId = 0 }, "MemberStatusId"],
        [Valid with { StudentBatchId = 0 }, "StudentBatchId"],
        [Valid with { MembershipFee = -1 }, "MembershipFee"],
        [Valid with { MembershipFee = 100_000_000 }, "MembershipFee"],
        [Valid with { DateOfBirth = DateOnly.FromDateTime(DateTime.Now).AddDays(2) }, "DateOfBirth"],
        [Valid with { PhonePrimary = new string('1', 31) }, "PhonePrimary"],
        [Valid with { VAction = "DELETE" }, "VAction"],
        [Valid with { VAction = "UPDATE", Id = 0 }, "Id"],
    ];

    [Theory]
    [MemberData(nameof(InvalidCommands))]
    public async Task Validator_RejectsBadValues(ActionMemberCommand command, string field)
    {
        var result = await new ActionMemberValidator().ValidateAsync(command);

        result.Errors.Should().Contain(e => e.PropertyName == field);
    }

    [Fact]
    public async Task GetAll_MapsBatchLimit()
    {
        _repo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MemberModel { EntranceId = 7, StudentBatchId = 3, MaxBooksAllowed = 5 }]);

        var members = await new GetAllMembersHandler(_repo.Object).Handle(new GetAllMembersQuery(), default);

        members.Should().ContainSingle()
            .Which.Should().BeEquivalentTo(new { EntranceId = 7L, StudentBatchId = 3L, MaxBooksAllowed = 5, FaceVectorStored = false });
    }

    [Fact]
    public async Task GetById_UnknownMember_ReturnsNull()
    {
        var result = await new GetMemberByIdHandler(_repo.Object).Handle(new GetMemberByIdQuery(1), default);

        result.Should().BeNull();
    }

    [Fact]
    public async Task Search_BlankTerm_ReturnsNothingWithoutQuerying()
    {
        var result = await new SearchMembersHandler(_repo.Object).Handle(new SearchMembersQuery("  "), default);

        result.Should().BeEmpty();
        _repo.VerifyNoOtherCalls();
    }

    [Fact]
    public void ListDto_CarriesNoPersonalDetails()
    {
        typeof(MemberDto).GetProperties().Select(p => p.Name)
            .Should().NotContain(["Email", "Address", "DateOfBirth", "Notes"]);
    }

    [Theory]
    [InlineData(typeof(MemberDto))]
    [InlineData(typeof(MemberDetailDto))]
    public void Dtos_ExposeNoFaceDataExceptTheFlag(Type dto)
    {
        dto.GetProperties().Where(p => p.Name.Contains("Face"))
            .Should().ContainSingle()
            .Which.PropertyType.Should().Be(typeof(bool));
    }
}
