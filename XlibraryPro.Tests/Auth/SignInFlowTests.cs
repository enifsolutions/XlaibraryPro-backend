using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using XlibraryPro.Application.Features.Auth.Commands;
using XlibraryPro.Application.Features.Auth.DTOs;
using XlibraryPro.Infrastructure.Security;
using XlibraryPro.Tests.Database;

namespace XlibraryPro.Tests.Auth;

/// <summary>Sign-in over HTTP against lms_test.</summary>
[Collection(DatabaseCollection.Name)]
public class SignInFlowTests(TestDatabase database)
{
    private readonly string _password = Guid.NewGuid().ToString("N");

    private Task<TestLibrarian> CreateUserAsync(string role = "Administrator")
        => TestLibrarian.CreateAsync(database, role, new BcryptPasswordHasher().Hash(_password));

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
        => client.PostAsJsonAsync("/api/auth/login", new { email, password });

    private static Task<HttpResponseMessage> RefreshAsync(HttpClient client, string token)
        => client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = token });

    [Fact]
    public async Task SignIn_Call_Refresh_SignOut()
    {
        await using var user = await CreateUserAsync();
        using var factory = new ApiFactory(database.ConnectionString);
        var client = factory.CreateClient();

        var login = await LoginAsync(client, user.Email, _password);
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = (await login.Content.ReadFromJsonAsync<AuthDto>())!;
        auth.User.Id.Should().Be(user.Id);
        auth.User.Permissions.Should().BeEquivalentTo("books", "members", "waive", "staff");
        auth.ExpiresIn.Should().Be(900);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        (await client.GetAsync("/api/members")).StatusCode.Should().Be(HttpStatusCode.OK);

        var refreshed = (await (await RefreshAsync(client, auth.RefreshToken)).Content.ReadFromJsonAsync<AuthDto>())!;
        refreshed.RefreshToken.Should().NotBe(auth.RefreshToken);

        (await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = refreshed.RefreshToken }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await RefreshAsync(client, refreshed.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await RefreshAsync(client, auth.RefreshToken)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task EveryRefusal_LooksTheSame()
    {
        await using var user = await CreateUserAsync();
        await using var inactive = await CreateUserAsync();
        await inactive.DeactivateAsync();
        using var factory = new ApiFactory(database.ConnectionString);
        var client = factory.CreateClient();

        var refusals = new List<HttpResponseMessage>
        {
            await LoginAsync(client, user.Email, "wrong password"),
            await LoginAsync(client, "nobody@staff.test", _password),
            await LoginAsync(client, inactive.Email, _password),
            await LoginAsync(client, user.Email, ""),
        };
        for (var i = 0; i < 5; i++)
            await LoginAsync(client, user.Email, "wrong password");
        // Locked now: the right password is refused too.
        refusals.Add(await LoginAsync(client, user.Email, _password));

        var bodies = new List<string>();
        foreach (var response in refusals)
        {
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            bodies.Add(await response.Content.ReadAsStringAsync());
        }
        bodies.Distinct().Should().ContainSingle();
    }

    [Fact]
    public async Task AStoredValueThatIsNotAHash_IsJustAWrongPassword()
    {
        await using var user = await TestLibrarian.CreateAsync(database, hash: "plain-text");
        using var factory = new ApiFactory(database.ConnectionString);

        (await LoginAsync(factory.CreateClient(), user.Email, "plain-text"))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public void Commands_DoNotPrintTheirSecrets()
    {
        new LoginCommand { Password = _password }.ToString().Should().NotContain(_password);
        new RefreshTokenCommand { RefreshToken = _password }.ToString().Should().NotContain(_password);
    }
}
