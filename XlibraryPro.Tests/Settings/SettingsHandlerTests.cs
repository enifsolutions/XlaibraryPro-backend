using FluentAssertions;
using Moq;
using XlibraryPro.Application.Features.Settings.Commands.ActionClosedDay;
using XlibraryPro.Application.Features.Settings.Commands.ActionLoanSetting;
using XlibraryPro.Application.Features.Settings.Queries;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Settings;

namespace XlibraryPro.Tests.Settings;

public class SettingsHandlerTests
{
    private readonly Mock<ILoanSettingRepository> _loan = new();
    private readonly Mock<IClosedDayRepository> _days = new();

    private ActionLoanSettingHandler LoanHandler => new(_loan.Object, new ActionLoanSettingValidator());
    private ActionClosedDayHandler DayHandler => new(_days.Object, new ActionClosedDayValidator());

    private static ActionLoanSettingCommand Rules => new()
    {
        LoanPeriodDays = 14, MaxBooks = 3, FineRatePerDay = 50m, MaxRenewals = 2, VAction = "UPDATE"
    };

    [Fact]
    public async Task LoanSettings_ValidCommand_IsWritten()
    {
        LoanSettingModel? written = null;
        _loan.Setup(r => r.ActionAsync(It.IsAny<LoanSettingModel>(), "UPDATE", It.IsAny<CancellationToken>()))
            .Callback<LoanSettingModel, string, CancellationToken>((s, _, _) => written = s)
            .ReturnsAsync(1);

        var result = await LoanHandler.Handle(Rules with { FineRatePerDay = 12.50m, MaxRenewals = 0 }, default);

        result.Succeeded.Should().BeTrue();
        written.Should().BeEquivalentTo(new { LoanPeriodDays = 14, MaxBooks = 3, FineRatePerDay = 12.50m, MaxRenewals = 0 });
    }

    public static TheoryData<ActionLoanSettingCommand, string> BadRules => new()
    {
        { Rules with { LoanPeriodDays = null }, "LoanPeriodDays" },
        { Rules with { LoanPeriodDays = 0 }, "LoanPeriodDays" },
        { Rules with { LoanPeriodDays = 366 }, "LoanPeriodDays" },
        { Rules with { MaxBooks = 0 }, "MaxBooks" },
        { Rules with { MaxBooks = 51 }, "MaxBooks" },
        { Rules with { FineRatePerDay = null }, "FineRatePerDay" },
        { Rules with { FineRatePerDay = -1m }, "FineRatePerDay" },
        { Rules with { FineRatePerDay = 1.005m }, "FineRatePerDay" },
        { Rules with { MaxRenewals = -1 }, "MaxRenewals" },
        { Rules with { MaxRenewals = 11 }, "MaxRenewals" },
    };

    [Theory]
    [MemberData(nameof(BadRules))]
    public async Task LoanSettings_BadValue_IsRefused(ActionLoanSettingCommand command, string field)
    {
        var result = await LoanHandler.Handle(command, default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainKey(field);
        _loan.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ClosedDay_Weekly_DropsTheDate()
    {
        ClosedDayModel? written = null;
        _days.Setup(r => r.ActionAsync(It.IsAny<ClosedDayModel>(), "ADD", It.IsAny<CancellationToken>()))
            .Callback<ClosedDayModel, string, CancellationToken>((d, _, _) => written = d)
            .ReturnsAsync(new ClosedDayActionOutcome(1, 9));

        var result = await DayHandler.Handle(new ActionClosedDayCommand
        {
            VAction = "ADD", IsRecurring = true, RecurrenceDay = 0, CloseDate = new DateOnly(2026, 1, 1), Reason = "  "
        }, default);

        result.CloseDayId.Should().Be(9);
        written!.CloseDate.Should().BeNull();
        written.RecurrenceDay.Should().Be(0);
        written.Reason.Should().BeNull();
    }

    public static TheoryData<ActionClosedDayCommand, string> BadDays => new()
    {
        { new ActionClosedDayCommand { VAction = "ADD" }, "CloseDate" },
        { new ActionClosedDayCommand { VAction = "ADD", IsRecurring = true }, "RecurrenceDay" },
        { new ActionClosedDayCommand { VAction = "ADD", IsRecurring = true, RecurrenceDay = 7 }, "RecurrenceDay" },
        { new ActionClosedDayCommand { VAction = "ADD", CloseDate = new DateOnly(2026, 1, 1), Reason = new string('x', 301) }, "Reason" },
        { new ActionClosedDayCommand { VAction = "UPDATE", CloseDate = new DateOnly(2026, 1, 1) }, "Id" },
        { new ActionClosedDayCommand { VAction = "DELETE" }, "Id" },
    };

    [Theory]
    [MemberData(nameof(BadDays))]
    public async Task ClosedDay_BadValue_IsRefused(ActionClosedDayCommand command, string field)
    {
        var result = await DayHandler.Handle(command, default);

        result.Succeeded.Should().BeFalse();
        result.Errors.Should().ContainKey(field);
        _days.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Queries_MapTheStoredValues()
    {
        _loan.Setup(r => r.GetAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LoanSettingModel { LoanPeriodDays = 7, MaxBooks = 2, FineRatePerDay = 25m, MaxRenewals = 1 });
        _days.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ClosedDayModel { CloseDayId = 4, IsRecurring = true, RecurrenceDay = 6 }]);

        (await new GetLoanSettingHandler(_loan.Object).Handle(new(), default))
            .Should().BeEquivalentTo(new { LoanPeriodDays = 7, MaxBooks = 2, FineRatePerDay = 25m, MaxRenewals = 1 });
        (await new GetClosedDaysHandler(_days.Object).Handle(new(), default))
            .Should().ContainSingle(d => d.CloseDayId == 4 && d.RecurrenceDay == 6);
        (await new GetClosedDayByIdHandler(_days.Object).Handle(new(5), default)).Should().BeNull();
    }
}
