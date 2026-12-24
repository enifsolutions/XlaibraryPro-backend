using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using XlibraryPro.Application.Common.Interfaces;

namespace XlibraryPro.Infrastructure.Services.AI;

public sealed class ClaudeOptions
{
    public const string DefaultModel = "claude-opus-5-6";

    public required string ApiKey { get; init; }
    public string Model { get; init; } = DefaultModel;
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>How long an answer is reused, so that opening the dashboard does not pay for a call each time.</summary>
    public TimeSpan CacheFor { get; init; } = TimeSpan.FromHours(6);

    /// <summary>How long after a failed call before trying again; the built-in rules answer meanwhile.</summary>
    public TimeSpan RetryAfter { get; init; } = TimeSpan.FromMinutes(10);
}

/// <summary>
/// Asks the Claude Messages API, sending <see cref="InsightData"/> and nothing else from the library.
/// Any failure falls back to the built-in rules. Must be a singleton: it holds the cache and the retry time.
/// Payloads and exception messages are never logged.
/// </summary>
public sealed class ClaudeInsightProvider(
    HttpClient http, ClaudeOptions options, TimeProvider clock, ILogger<ClaudeInsightProvider> logger)
    : IInsightProvider
{
    private const string Endpoint = "https://api.anthropic.com/v1/messages";

    private const string SystemPrompt =
        "You advise a school librarian. The user message is JSON with aggregate figures from the library. " +
        "Money is in Sri Lankan rupees (write Rs). MonthsAgo 0 is the current month, which is only " +
        "DayOfMonth days old, so do not call it a drop just because it is unfinished. " +
        "Give two to four short, practical observations, one sentence each, in plain English. " +
        "Use only the figures given; do not invent causes, books or people.";

    private const int MaxItems = 4;
    private const int MaxLength = 300;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private (Insights Value, DateTimeOffset Until)? _cached;
    private DateTimeOffset _retryAt;

    public async Task<Insights> GetInsightsAsync(InsightData data, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct);
        try
        {
            if (_cached is { } hit && clock.GetUtcNow() < hit.Until)
                return hit.Value;

            // Built-in text is never kept: it costs nothing and must state the current figures.
            if (clock.GetUtcNow() < _retryAt)
                return RuleBasedInsightProvider.Build(data);

            if (await AskAsync(data) is not { } answer)
            {
                _retryAt = clock.GetUtcNow() + options.RetryAfter;
                return RuleBasedInsightProvider.Build(data);
            }

            _cached = (answer, clock.GetUtcNow() + options.CacheFor);
            return answer;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Null when there is no usable answer. The caller's token is deliberately not used: a page that
    /// is closed early must not throw away a call that has been paid for.
    /// </summary>
    private async Task<Insights?> AskAsync(InsightData data)
    {
        try
        {
            using var timeout = new CancellationTokenSource(options.Timeout);
            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = JsonContent.Create(Body(data)),
            };
            request.Headers.Add("x-api-key", options.ApiKey);
            request.Headers.Add("anthropic-version", "2023-06-01");

            using var response = await http.SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("AI insights: the API answered {StatusCode}", (int)response.StatusCode);
                return null;
            }

            return Read(await response.Content.ReadAsStringAsync(timeout.Token));
        }
        catch (Exception ex)
        {
            logger.LogWarning("AI insights: the call failed ({ErrorType})", ex.GetType().Name);
            return null;
        }
    }

    private JsonObject Body(InsightData data) => new()
    {
        ["model"] = options.Model,
        // Thinking counts towards this limit, so it is well above the size of the answer.
        ["max_tokens"] = 4000,
        ["system"] = SystemPrompt,
        ["messages"] = new JsonArray(new JsonObject
        {
            ["role"] = "user",
            ["content"] = JsonSerializer.Serialize(data),
        }),
        ["output_config"] = new JsonObject
        {
            ["effort"] = "low",
            ["format"] = new JsonObject
            {
                ["type"] = "json_schema",
                ["schema"] = new JsonObject
                {
                    ["type"] = "object",
                    ["properties"] = new JsonObject
                    {
                        ["insights"] = new JsonObject
                        {
                            ["type"] = "array",
                            ["items"] = new JsonObject { ["type"] = "string" },
                        },
                    },
                    ["required"] = new JsonArray("insights"),
                    ["additionalProperties"] = false,
                },
            },
        },
    };

    private Insights? Read(string json)
    {
        using var reply = JsonDocument.Parse(json);
        var stopReason = reply.RootElement.GetProperty("stop_reason").GetString();
        // Refusals and cut-off answers do not follow the schema.
        if (stopReason != "end_turn")
        {
            logger.LogWarning("AI insights: unusable answer, stop reason {StopReason}", stopReason);
            return null;
        }

        var text = string.Concat(reply.RootElement.GetProperty("content").EnumerateArray()
            .Where(block => block.GetProperty("type").GetString() == "text")
            .Select(block => block.GetProperty("text").GetString()));

        using var answer = JsonDocument.Parse(text);
        var items = answer.RootElement.GetProperty("insights").EnumerateArray()
            .Select(item => item.GetString()?.Trim() ?? string.Empty)
            .Where(item => item.Length > 0)
            .Select(item => item.Length <= MaxLength ? item : item[..MaxLength] + "…")
            .Take(MaxItems)
            .ToList();

        return items.Count == 0 ? null : new Insights(InsightSources.Ai, items);
    }
}
