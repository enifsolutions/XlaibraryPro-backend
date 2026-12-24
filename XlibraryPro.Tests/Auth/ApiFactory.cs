using System.Net.Http.Headers;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using XlibraryPro.Application.Common.Interfaces;
using XlibraryPro.Domain.Models.Auth;

namespace XlibraryPro.Tests.Auth;

/// <summary>
/// The real API in memory. The "Testing" environment loads no user secrets, and the settings
/// added here override everything else, so it can only reach the database it is given.
/// </summary>
public sealed class ApiFactory(string? connectionString = null) : WebApplicationFactory<Program>
{
    // No server listens on port 1: a test that reaches the database by mistake fails at once.
    private const string NoDatabase = "Host=127.0.0.1;Port=1;Database=none;Username=none;Timeout=2";

    private readonly string _signingKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    /// <summary>The key this API signs and checks its tokens with.</summary>
    public string SigningKey => _signingKey;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = connectionString ?? NoDatabase,
                ["Jwt:SigningKey"] = _signingKey,
                ["Claude:ApiKey"] = "",
            }));
    }

    /// <summary>A client with a valid access token carrying these permissions.</summary>
    public HttpClient CreateClientFor(params string[] permissions)
    {
        var librarian = new LibrarianModel
        {
            LibrarianId = 1,
            CanManageBooks = permissions.Contains("books"),
            CanManageMembers = permissions.Contains("members"),
            CanWaiveFines = permissions.Contains("waive"),
            CanManageStaff = permissions.Contains("staff"),
        };
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", Services.GetRequiredService<ITokenService>().CreateAccessToken(librarian));
        return client;
    }
}
