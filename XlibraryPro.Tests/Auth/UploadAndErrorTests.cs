using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging.Abstractions;
using XlibraryPro.API.Middleware;
using XlibraryPro.Domain.Entities;

namespace XlibraryPro.Tests.Auth;

/// <summary>Uploads may only create a server-named image in a known folder; errors say nothing inside.</summary>
public class UploadAndErrorTests : IDisposable
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3, 4, 5];

    // The web root sits two levels down, so that a file that climbs out still lands in this folder.
    private readonly string _root = Directory.CreateTempSubdirectory("xlib-upload-").FullName;
    private readonly ApiFactory _factory = new();
    private readonly WebApplicationFactory<Program> _app;
    private readonly HttpClient _client;

    public UploadAndErrorTests()
    {
        var webRoot = Directory.CreateDirectory(Path.Combine(_root, "a", "wwwroot")).FullName;
        _app = _factory.WithWebHostBuilder(builder => builder.UseWebRoot(webRoot));
        _client = _app.CreateClient();
        _client.DefaultRequestHeaders.Authorization =
            _factory.CreateClientFor("books").DefaultRequestHeaders.Authorization;
    }

    public void Dispose()
    {
        _app.Dispose();
        _factory.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private Task<HttpResponseMessage> UploadAsync(string query, byte[] bytes, string name = "cover.png")
        => _client.PostAsync($"/api/upload/image{query}", new MultipartFormDataContent
        {
            { new ByteArrayContent(bytes), "file", name },
        });

    private string[] Files() => Directory.GetFiles(_root, "*", SearchOption.AllDirectories);

    [Theory]
    [InlineData("..")]
    [InlineData("../..")]
    [InlineData("../../escaped")]
    [InlineData("covers/../..")]
    [InlineData("..\\..")]
    [InlineData("/tmp")]
    [InlineData("/etc/cron.d")]
    [InlineData("C:\\temp")]
    [InlineData("anything")]
    public async Task AFolderThatIsNotKnown_IsRefused(string folder)
    {
        var response = await UploadAsync($"?folder={Uri.EscapeDataString(folder)}", Png);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Files().Should().BeEmpty();
    }

    [Theory]
    [InlineData("../../../escaped.html")]
    [InlineData("/tmp/escaped.aspx")]
    public async Task TheServerChoosesTheName_AndTheExtensionFollowsTheContent(string name)
    {
        var response = await UploadAsync(
            $"?folder=covers&filename={Uri.EscapeDataString(name)}", Png, name);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var url = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("url").GetString()!;
        url.Should().MatchRegex(@"^/images/covers/[0-9a-f-]{36}\.png$");
        Files().Should().ContainSingle().Which.Should().EndWith(Path.GetFileName(url));
    }

    [Theory]
    [InlineData("<html><script>alert(1)</script></html>")]
    [InlineData("GIF")]
    public async Task ContentThatIsNotAnImage_IsRefused(string content)
    {
        var response = await UploadAsync("?folder=covers", Encoding.ASCII.GetBytes(content), "cover.jpg");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        Files().Should().BeEmpty();
    }

    [Fact]
    public async Task ThereIsNoGeneralFileUpload()
        => (await _client.PostAsync("/api/upload/file", new MultipartFormDataContent
        {
            { new ByteArrayContent(Png), "file", "a.png" },
        })).StatusCode.Should().Be(HttpStatusCode.NotFound);

    private static async Task<(int Status, string Body)> HandleAsync(Action fail)
    {
        var middleware = new ExceptionMiddleware(
            _ => { fail(); return Task.CompletedTask; }, NullLogger<ExceptionMiddleware>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        return (context.Response.StatusCode, await new StreamReader(context.Response.Body).ReadToEndAsync());
    }

    [Fact]
    public async Task AnUnexpectedError_SaysNothingAboutItself()
    {
        foreach (var error in new Exception[] { new("secret detail"), new ArgumentException("secret detail") })
        {
            var (status, body) = await HandleAsync(() => throw error);

            status.Should().Be(500);
            body.Should().Contain(ExceptionMiddleware.GenericError).And.NotContain("secret");
        }
    }

    [Fact]
    public async Task ADomainCheck_StillExplainsItself()
    {
        var (status, body) = await HandleAsync(() => _ = new Book(0, " ", 1, 1, 1, 1));

        status.Should().Be(400);
        body.Should().Contain("Book title cannot be empty.");
    }
}
