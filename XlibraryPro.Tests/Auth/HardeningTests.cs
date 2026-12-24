using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace XlibraryPro.Tests.Auth;

/// <summary>Sign-in rate limit and browser headers. No database is reached.</summary>
public class HardeningTests
{
    private static WebApplicationFactory<Program> WithLimit(ApiFactory factory, int permits)
        => factory.WithWebHostBuilder(b => b.UseSetting("LoginRateLimit:PermitsPerMinute", permits.ToString()));

    // An empty body is refused by validation, before any database call.
    private static Task<HttpResponseMessage> SignInAsync(HttpClient client)
        => client.PostAsJsonAsync("/api/auth/login", new { });

    [Fact]
    public async Task SignIn_IsLimitedToTheConfiguredNumberPerMinute()
    {
        using var factory = new ApiFactory();
        using var app = WithLimit(factory, 2);
        using var client = app.CreateClient();

        (await SignInAsync(client)).StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);
        (await SignInAsync(client)).StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);
        (await SignInAsync(client)).StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        // Only sign-in is limited.
        (await client.GetAsync("/api/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task TheDefaultLimitIsGenerous()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        for (var attempt = 0; attempt < 30; attempt++)
            (await SignInAsync(client)).StatusCode.Should().NotBe(HttpStatusCode.TooManyRequests);
    }

    // Without this the web app cannot read how many rows a paged list has.
    [Fact]
    public async Task TheWebAppMayReadTheTotalCountHeader()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/health");
        request.Headers.Add("Origin", "http://localhost:3130");

        var response = await client.SendAsync(request);

        response.Headers.GetValues("Access-Control-Expose-Headers").Should().ContainSingle()
            .Which.Should().Contain("X-Total-Count");
    }

    [Theory]
    [InlineData("/api/health")]
    [InlineData("/images/covers/missing.png")]
    public async Task ResponsesTellTheBrowserNotToGuessTheType(string url)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
    }

    [Fact]
    public async Task AnUploadedImageIsServedWithNosniff()
    {
        var root = Directory.CreateTempSubdirectory("xlib-static-").FullName;
        try
        {
            var covers = Directory.CreateDirectory(Path.Combine(root, "images", "covers")).FullName;
            await File.WriteAllBytesAsync(Path.Combine(covers, "a.png"), [0x89, 0x50, 0x4E, 0x47]);
            using var factory = new ApiFactory();
            using var app = factory.WithWebHostBuilder(b => b.UseWebRoot(root));
            using var client = app.CreateClient();

            var response = await client.GetAsync("/images/covers/a.png");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Headers.GetValues("X-Content-Type-Options").Should().Equal("nosniff");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
