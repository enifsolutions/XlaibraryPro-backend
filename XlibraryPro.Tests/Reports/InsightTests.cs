using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using XlibraryPro.Application;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Application.Features.AI.Queries.GetDashboardInsights;
using XlibraryPro.Domain.Interfaces;
using XlibraryPro.Domain.Models.Reports;
using XlibraryPro.Infrastructure;
using XlibraryPro.Infrastructure.Services.AI;

namespace XlibraryPro.Tests.Reports;

/// <summary>No test here reaches the network: the HTTP handler is a stand-in.</summary>
public class InsightTests
{
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 3, 5, 10, 0, 0, TimeSpan.Zero));
    private readonly FakeApi _api = new();
    private readonly ListLogger _log = new();

    private static readonly InsightData Data = new(
        5, 100, 200, 20, 50, 40, 20, 5, 1250, 3, 12, 30, 100, 400,
        [new InsightMonth(1, 30, 28, 400, 50), new InsightMonth(0, 12, 9, 100, 0)]);

    private ClaudeInsightProvider Provider(TimeSpan? timeout = null) => new(
        new HttpClient(_api),
        new ClaudeOptions { ApiKey = "test-key", Timeout = timeout ?? TimeSpan.FromSeconds(5) },
        _clock, _log);

    private static string Reply(string stopReason, string text) => JsonSerializer.Serialize(new
    {
        stop_reason = stopReason,
        content = new object[] { new { type = "thinking", thinking = "" }, new { type = "text", text } },
    });

    private static readonly string Good = Reply("end_turn", """{"insights":["Chase overdue loans.","Collect fines."]}""");

    // ── What leaves the machine ──────────────────────────────────────────────

    [Fact]
    public void Payload_CanHoldNumbersOnly()
    {
        Type[] numbers = [typeof(int), typeof(decimal)];

        typeof(InsightData).GetProperties().Where(p => p.Name != nameof(InsightData.Months))
            .Should().OnlyContain(p => numbers.Contains(p.PropertyType));
        typeof(InsightData).GetProperty(nameof(InsightData.Months))!.PropertyType
            .Should().Be(typeof(IReadOnlyList<InsightMonth>));
        typeof(InsightMonth).GetProperties().Should().OnlyContain(p => numbers.Contains(p.PropertyType));
    }

    [Fact]
    public async Task Request_CarriesNoMemberDataOrBookTitles()
    {
        // The repository can also return names and titles; none of it may be sent.
        var repo = new Mock<IReportRepository>();
        repo.Setup(r => r.GetSummaryAsync(It.IsAny<DateOnly>(), default))
            .ReturnsAsync(new LibrarySummaryModel { ActiveLoans = 3, OverdueLoans = 1, ActiveMembers = 9 });
        repo.Setup(r => r.GetMonthlyActivityAsync(It.IsAny<DateOnly>(), 6, default))
            .ReturnsAsync([new MonthlyActivityModel { MonthStart = new DateOnly(2025, 12, 1), Loans = 4 }]);
        repo.Setup(r => r.GetDashboardLoansAsync(It.IsAny<DateOnly>(), It.IsAny<bool>(), It.IsAny<int>(), default))
            .ReturnsAsync([new DashboardLoanModel { LoanId = 987654321, MemberName = "Nimasha Perera", BookTitle = "Secret Title" }]);
        repo.Setup(r => r.GetTopBooksAsync(It.IsAny<DateOnly>(), It.IsAny<DateOnly>(), It.IsAny<int>(), default))
            .ReturnsAsync([new TopBookModel { BookId = 123456789, BookTitle = "Secret Title", LoanCount = 2 }]);
        _api.Respond = () => (HttpStatusCode.OK, Good);

        await new GetDashboardInsightsHandler(repo.Object, Provider(), _clock).Handle(new(), default);

        var body = _api.Bodies.Should().ContainSingle().Subject;
        body.Should().NotContainAny("Nimasha", "Perera", "Secret Title", "987654321", "123456789", "test-key");

        using var request = JsonDocument.Parse(body);
        var content = request.RootElement.GetProperty("messages")[0].GetProperty("content").GetString()!;
        using var payload = JsonDocument.Parse(content);
        Leaves(payload.RootElement).Should().OnlyContain(kind => kind == JsonValueKind.Number);
        payload.RootElement.GetProperty("Months")[0].GetProperty("MonthsAgo").GetInt32().Should().Be(3);

        repo.Verify(r => r.GetDashboardLoansAsync(It.IsAny<DateOnly>(), It.IsAny<bool>(), It.IsAny<int>(), default), Times.Never);
    }

    private static IEnumerable<JsonValueKind> Leaves(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Leaves(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Leaves),
        var kind => [kind],
    };

    // ── The Claude provider ─────────────────────────────────────────────────

    [Fact]
    public async Task Answer_IsReturnedAsAi_AndRequestIsWellFormed()
    {
        _api.Respond = () => (HttpStatusCode.OK, Good);

        var result = await Provider().GetInsightsAsync(Data);

        result.Source.Should().Be("ai");
        result.Items.Should().Equal("Chase overdue loans.", "Collect fines.");
        _api.Headers["x-api-key"].Should().Be("test-key");
        _api.Headers["anthropic-version"].Should().Be("2023-06-01");
        _api.Address.Should().Be("https://api.anthropic.com/v1/messages");
        using var request = JsonDocument.Parse(_api.Bodies[0]);
        request.RootElement.GetProperty("model").GetString().Should().Be("claude-opus-5-6");
        request.RootElement.GetProperty("output_config").GetProperty("format").GetProperty("type")
            .GetString().Should().Be("json_schema");
    }

    [Fact]
    public async Task Answer_IsCachedUntilItExpires()
    {
        _api.Respond = () => (HttpStatusCode.OK, Good);
        var provider = Provider();

        await provider.GetInsightsAsync(Data);
        _clock.Now += TimeSpan.FromHours(5);
        await provider.GetInsightsAsync(Data with { OverdueLoans = 9 });
        _api.Bodies.Should().HaveCount(1);

        _clock.Now += TimeSpan.FromHours(2);
        await provider.GetInsightsAsync(Data);
        _api.Bodies.Should().HaveCount(2);
    }

    [Fact]
    public async Task ConcurrentPageLoads_MakeOneCall()
    {
        _api.Respond = () => (HttpStatusCode.OK, Good);
        _api.Delay = TimeSpan.FromMilliseconds(50);
        var provider = Provider();

        await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => provider.GetInsightsAsync(Data)));

        _api.Bodies.Should().HaveCount(1);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, """{"error":{"message":"secret detail"}}""")]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    [InlineData(HttpStatusCode.InternalServerError, "oops")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, """{"content":[]}""")]
    [InlineData(HttpStatusCode.OK, """{"stop_reason":"refusal","content":[]}""")]
    [InlineData(HttpStatusCode.OK, """{"stop_reason":"max_tokens","content":[{"type":"text","text":"{\"ins"}]}""")]
    [InlineData(HttpStatusCode.OK, """{"stop_reason":"end_turn","content":[{"type":"text","text":"{\"insights\":[]}"}]}""")]
    public async Task UnusableAnswer_FallsBackToBuiltIn_AndIsNotRetriedAtOnce(HttpStatusCode code, string body)
    {
        _api.Respond = () => (code, body);
        var provider = Provider();

        var result = await provider.GetInsightsAsync(Data);
        await provider.GetInsightsAsync(Data);

        result.Should().BeEquivalentTo(RuleBasedInsightProvider.Build(Data));
        _api.Bodies.Should().HaveCount(1);
        _log.Messages.Should().NotContain(m => m.Contains("secret detail") || m.Contains("test-key"));

        _clock.Now += TimeSpan.FromMinutes(11);
        await provider.GetInsightsAsync(Data);
        _api.Bodies.Should().HaveCount(2);
    }

    [Fact]
    public async Task AfterAFailure_BuiltInTextFollowsTheCurrentFigures()
    {
        _api.Respond = () => (HttpStatusCode.InternalServerError, "");
        var provider = Provider();
        await provider.GetInsightsAsync(Data);
        var changed = Data with { OverdueLoans = 9 };

        _clock.Now += TimeSpan.FromMinutes(5);
        var result = await provider.GetInsightsAsync(changed);

        result.Should().BeEquivalentTo(RuleBasedInsightProvider.Build(changed));
        _api.Bodies.Should().HaveCount(1);
    }

    [Fact]
    public async Task NetworkError_FallsBack_WithoutLoggingTheMessage()
    {
        _api.Respond = () => throw new HttpRequestException("secret detail");

        var result = await Provider().GetInsightsAsync(Data);

        result.Source.Should().Be("built-in");
        _log.Messages.Should().ContainSingle().Which.Should().Contain("HttpRequestException").And.NotContain("secret");
    }

    [Fact]
    public async Task Timeout_FallsBack()
    {
        _api.Respond = () => (HttpStatusCode.OK, Good);
        _api.Delay = TimeSpan.FromSeconds(30);

        var result = await Provider(TimeSpan.FromMilliseconds(50)).GetInsightsAsync(Data);

        result.Source.Should().Be("built-in");
    }

    // ── Built-in rules and registration ─────────────────────────────────────

    [Fact]
    public void BuiltIn_StatesTheFigures()
        => RuleBasedInsightProvider.Build(Data).Items.Should().Equal(
            "5 of 20 open loans (25%) are overdue. Follow up the oldest ones first.",
            "Rs 1,250 in unpaid fines is waiting on 3 records.",
            "12 loans issued so far this month, against 30 in the whole of last month.",
            "10% of copies are out on loan.");

    [Theory]
    [InlineData(1, 1, "1 of 1 open loan (100%) is overdue. Follow it up soon.")]
    [InlineData(20, 1, "1 of 20 open loans (5%) is overdue. Follow it up soon.")]
    [InlineData(1, 0, "The 1 open loan is not overdue.")]
    [InlineData(2, 0, "None of the 2 open loans is overdue.")]
    public void BuiltIn_WordsOneLoanInTheSingular(int active, int overdue, string expected)
        => RuleBasedInsightProvider.Build(Data with { ActiveLoans = active, OverdueLoans = overdue, LoansThisMonth = 1 })
            .Items.Should().Contain(expected)
            .And.Contain("1 loan issued so far this month, against 30 in the whole of last month.");

    [Fact]
    public void BuiltIn_SaysSoWhenThereIsNothing()
        => RuleBasedInsightProvider.Build(new InsightData(1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, []))
            .Items.Should().ContainSingle().Which.Should().Contain("not enough activity");

    [Theory]
    [InlineData(null, typeof(RuleBasedInsightProvider))]
    [InlineData("  ", typeof(RuleBasedInsightProvider))]
    [InlineData("test-key", typeof(ClaudeInsightProvider))]
    public void Provider_IsClaudeOnlyWhenAKeyIsConfigured(string? key, Type expected)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Claude:ApiKey"] = key }).Build());
        services.AddApplication();
        services.AddInfrastructure();

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IInsightProvider>().Should().BeOfType(expected);
    }

    private sealed class FakeApi : HttpMessageHandler
    {
        public Func<(HttpStatusCode, string)> Respond { get; set; } = () => throw new InvalidOperationException();
        public TimeSpan Delay { get; set; }
        public List<string> Bodies { get; } = [];
        public Dictionary<string, string> Headers { get; } = [];
        public string? Address { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Address = request.RequestUri!.ToString();
            foreach (var header in request.Headers)
                Headers[header.Key] = string.Join(",", header.Value);
            Bodies.Add(await request.Content!.ReadAsStringAsync(ct));
            await Task.Delay(Delay, ct);
            var (code, body) = Respond();
            return new HttpResponseMessage(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private sealed class ListLogger : ILogger<ClaudeInsightProvider>
    {
        public List<string> Messages { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> format)
            => Messages.Add(format(state, error) + error);
    }
}
