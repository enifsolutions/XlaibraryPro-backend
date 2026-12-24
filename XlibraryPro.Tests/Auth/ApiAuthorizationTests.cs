using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using XlibraryPro.Infrastructure.Security;

namespace XlibraryPro.Tests.Auth;

public class ApiAuthorizationTests : IDisposable
{
    /// <summary>The only endpoints that may be called without signing in.</summary>
    private static readonly string[] Anonymous = ["POST api/auth/login", "POST api/auth/refresh", "GET api/health"];

    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    private List<(string Method, RouteEndpoint Endpoint)> Endpoints()
    {
        _factory.CreateClient().Dispose();
        return _factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Cast<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => (method, e)))
            .ToList();
    }

    private static string Name(string method, RouteEndpoint endpoint)
        => $"{method} {endpoint.RoutePattern.RawText!.TrimStart('/').Replace("[controller]", "")}".ToLowerInvariant();

    private static string Url(RouteEndpoint endpoint)
        => "/" + Regex.Replace(endpoint.RoutePattern.RawText!.TrimStart('/'), @"\{[^}]+\}", "1");

    [Fact]
    public void OnlyLoginRefreshAndHealth_AllowAnonymousCalls()
    {
        var open = Endpoints()
            .Where(e => e.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => Name(e.Method, e.Endpoint));

        open.Should().BeEquivalentTo(Anonymous.Select(a => a.ToLowerInvariant()));
    }

    [Fact]
    public async Task EveryOtherEndpoint_Answers401WithoutAToken()
    {
        var endpoints = Endpoints();
        endpoints.Count.Should().BeGreaterThan(70, "the list must not be empty");
        var client = _factory.CreateClient();

        var wrong = new List<string>();
        foreach (var (method, endpoint) in endpoints)
        {
            if (endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
                continue;
            var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), Url(endpoint)));
            if (response.StatusCode != HttpStatusCode.Unauthorized)
                wrong.Add($"{Name(method, endpoint)} -> {(int)response.StatusCode}");
        }

        wrong.Should().BeEmpty();
    }

    [Fact]
    public async Task ATokenSignedWithAnotherKey_IsRefused()
    {
        using var other = new ApiFactory();
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = other.CreateClientFor("books").DefaultRequestHeaders.Authorization;

        (await client.GetAsync("/api/books")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData(JwtTokenService.Issuer, JwtTokenService.Audience, 10, false)]
    [InlineData(JwtTokenService.Issuer, JwtTokenService.Audience, -5, true)]
    [InlineData("someone-else", JwtTokenService.Audience, 10, true)]
    [InlineData(JwtTokenService.Issuer, "another-app", 10, true)]
    public async Task ATokenThatIsExpiredOrMeantForAnother_IsRefused(
        string issuer, string audience, int minutesLeft, bool refused)
    {
        var client = _factory.CreateClient();
        var now = DateTime.UtcNow;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = new Dictionary<string, object> { ["sub"] = "1" },
            IssuedAt = now.AddMinutes(-20),
            NotBefore = now.AddMinutes(-20),
            Expires = now.AddMinutes(minutesLeft),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_factory.SigningKey)), SecurityAlgorithms.HmacSha256),
        });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/books");

        // The first case shows that the token made here is otherwise accepted.
        (response.StatusCode == HttpStatusCode.Unauthorized).Should().Be(refused);
    }

    [Theory]
    [InlineData("POST", "/api/books", "books")]
    [InlineData("PUT", "/api/books/1", "books")]
    [InlineData("DELETE", "/api/books/1", "books")]
    [InlineData("POST", "/api/books/bulk-upload", "books")]
    [InlineData("POST", "/api/book-copies", "books")]
    [InlineData("PUT", "/api/book-copies/1", "books")]
    [InlineData("DELETE", "/api/book-copies/1", "books")]
    [InlineData("POST", "/api/upload/image", "books")]
    [InlineData("POST", "/api/members", "members")]
    [InlineData("PUT", "/api/members/1", "members")]
    [InlineData("POST", "/api/fines/1/waive", "waive")]
    [InlineData("PUT", "/api/settings/loan", "staff")]
    [InlineData("POST", "/api/settings/closed-days", "staff")]
    [InlineData("PUT", "/api/settings/closed-days/1", "staff")]
    [InlineData("DELETE", "/api/settings/closed-days/1", "staff")]
    [InlineData("POST", "/api/master/languages", "books")]
    [InlineData("POST", "/api/master/book-types", "books")]
    [InlineData("POST", "/api/master/book-statuses", "books")]
    [InlineData("POST", "/api/master/shelf-types", "books")]
    [InlineData("POST", "/api/master/dewey-classes", "books")]
    [InlineData("POST", "/api/master/publishers", "books")]
    [InlineData("POST", "/api/master/authors", "books")]
    [InlineData("POST", "/api/master/genres", "books")]
    [InlineData("POST", "/api/master/member-statuses", "members")]
    [InlineData("POST", "/api/master/student-batches", "members")]
    [InlineData("POST", "/api/master/colour-codes", "members")]
    [InlineData("POST", "/api/master/loan-statuses", "staff")]
    public async Task AWrite_NeedsItsPermission(string method, string url, string permission)
    {
        var others = new[] { "books", "members", "waive", "staff" }.Where(p => p != permission).ToArray();

        var refused = await _factory.CreateClientFor(others).SendAsync(Request(method, url));
        var allowed = await _factory.CreateClientFor(permission).SendAsync(Request(method, url));

        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        // What happens next (bad input, no database) does not matter here.
        allowed.StatusCode.Should().NotBe(HttpStatusCode.Forbidden).And.NotBe(HttpStatusCode.Unauthorized);
    }

    // The upload endpoints only take forms; anything else is turned away before authorisation.
    private static HttpRequestMessage Request(string method, string url)
        => new(new HttpMethod(method), url)
        {
            Content = url.Contains("upload")
                ? new MultipartFormDataContent { { new StringContent("x"), "note" } }
                : new StringContent("{}", Encoding.UTF8, "application/json"),
        };

    [Fact]
    public async Task Health_AnswersAnyone()
        => (await _factory.CreateClient().GetAsync("/api/health")).StatusCode.Should().Be(HttpStatusCode.OK);

    [Theory]
    [InlineData("http://localhost:3130", true)]
    [InlineData("http://evil.example", false)]
    public async Task Cors_AllowsOnlyTheWebApp(string origin, bool allowed)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/books");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");

        var response = await _factory.CreateClient().SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().Be(allowed);
    }
}
