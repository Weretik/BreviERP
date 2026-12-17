using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Identity.AccessTokens;

/// <summary>
/// Managing personal access tokens over HTTP (CLI-001 SC-01, SC-02, SC-07..SC-11; D3, D7): the browser session makes,
/// lists and revokes tokens, a token never does; only the director switches CLI access and sees other people's tokens.
/// </summary>
[NonParallelizable]
public sealed class AccessTokenManagementApiTests
{
    private const string DirectorEmail = "director@brevi.test";
    private const string DirectorPassword = "Director-Pass-1";

    private IdentityApiHost _host = null!;
    private int _adminId;

    [OneTimeSetUp]
    public async Task StartHost()
    {
        _host = await IdentityApiHost.CreateAsync();
        using var admin = await AdminAsync();
        var director = await admin.Http.PostAsJsonAsync("/api/admin/users",
            new { email = DirectorEmail, fullName = "Директор", role = "Director", password = DirectorPassword });
        Assert.That(director.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        _adminId = await UserIdAsync(IdentityApiHost.AdminEmail);
    }

    [OneTimeTearDown]
    public async Task StopHost() => await _host.DisposeAsync();

    [SetUp]
    public async Task StartEachTestWithoutTokens()
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
        await db.AccessTokens.ExecuteDeleteAsync();
        await db.Users.Where(x => x.Id == _adminId).ExecuteUpdateAsync(set => set.SetProperty(x => x.CliAccessAllowed, true));
    }

    [Test]
    public async Task The_session_makes_lists_and_revokes_an_own_token()
    {
        using var admin = await AdminAsync();

        var created = await admin.Http.PostAsJsonAsync("/api/profile/access-tokens", new { name = "Ноутбук", lifetimeDays = 7 });
        var body = await created.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetGuid();
        var token = body.GetProperty("token").GetString()!;
        using var cli = _host.CreateTokenClient(token);
        var signedIn = await cli.GetAsync("/api/auth/session/me");
        var list = await admin.Http.GetFromJsonAsync<JsonElement>("/api/profile/access-tokens");
        var revoke = await admin.Http.DeleteAsync($"/api/profile/access-tokens/{id}");
        var revokeAgain = await admin.Http.DeleteAsync($"/api/profile/access-tokens/{id}");
        var afterRevoke = await cli.GetAsync("/api/auth/session/me");

        Assert.Multiple(() =>
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(token, Does.StartWith("brv_").And.Length.EqualTo(47));
            Assert.That(signedIn.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(list.GetArrayLength(), Is.EqualTo(1));
            Assert.That(list[0].GetProperty("prefix").GetString(), Is.EqualTo(token[4..12]));
            Assert.That(list[0].TryGetProperty("token", out _), Is.False);
            Assert.That(revoke.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(revokeAgain.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(afterRevoke.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task A_token_cannot_manage_tokens()
    {
        using var admin = await AdminAsync();
        var created = await admin.Http.PostAsJsonAsync("/api/profile/access-tokens", new { name = "CLI" });
        var token = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
        using var cli = _host.CreateTokenClient(token);

        var list = await cli.GetAsync("/api/profile/access-tokens");
        var create = await cli.PostAsJsonAsync("/api/profile/access-tokens", new { name = "Ще один" });
        var staffTokens = await cli.GetAsync($"/api/admin/users/{_adminId}/access-tokens");
        var switchAccess = await cli.PutAsJsonAsync($"/api/admin/users/{_adminId}/cli-access", new { allowed = true });

        Assert.Multiple(() =>
        {
            Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(create.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(staffTokens.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(switchAccess.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    [Test]
    public async Task Without_cli_access_no_token_is_made()
    {
        await SetCliAccessAsync(_adminId, false);
        using var admin = await AdminAsync();

        var created = await admin.Http.PostAsJsonAsync("/api/profile/access-tokens", new { name = "CLI" });

        Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task The_sixth_active_token_is_refused()
    {
        using var admin = await AdminAsync();
        for (var i = 1; i <= 5; i++)
        {
            var created = await admin.Http.PostAsJsonAsync("/api/profile/access-tokens", new { name = $"Токен {i}" });
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created), $"token {i}");
        }

        var sixth = await admin.Http.PostAsJsonAsync("/api/profile/access-tokens", new { name = "Токен 6" });

        Assert.That(sixth.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Only_the_director_switches_cli_access_and_sees_other_peoples_tokens()
    {
        using var admin = await AdminAsync();
        var created = await admin.Http.PostAsJsonAsync("/api/profile/access-tokens", new { name = "CLI" });
        var createdBody = await created.Content.ReadFromJsonAsync<JsonElement>();
        var tokenId = createdBody.GetProperty("id").GetGuid();
        using var cli = _host.CreateTokenClient(createdBody.GetProperty("token").GetString()!);

        var adminSwitches = await admin.Http.PutAsJsonAsync($"/api/admin/users/{_adminId}/cli-access", new { allowed = false });
        var adminLists = await admin.Http.GetAsync($"/api/admin/users/{_adminId}/access-tokens");
        using var director = await CookieAuthApiTests.SignInAsync(_host, DirectorEmail, DirectorPassword);
        var directorLists = await director.Http.GetFromJsonAsync<JsonElement>($"/api/admin/users/{_adminId}/access-tokens");
        var directorSwitchesOff = await director.Http.PutAsJsonAsync($"/api/admin/users/{_adminId}/cli-access", new { allowed = false });
        var staff = await director.Http.GetFromJsonAsync<JsonElement>("/api/admin/users");
        var tokenAfterSwitch = await cli.GetAsync("/api/auth/session/me");
        var directorRevokes = await director.Http.DeleteAsync($"/api/admin/users/{_adminId}/access-tokens/{tokenId}");
        var wrongOwner = await director.Http.DeleteAsync($"/api/admin/users/{_adminId + 1000}/access-tokens/{tokenId}");

        Assert.Multiple(() =>
        {
            Assert.That(adminSwitches.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(adminLists.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(directorLists.GetArrayLength(), Is.EqualTo(1));
            Assert.That(directorSwitchesOff.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(staff.EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == _adminId)
                .GetProperty("cliAccessAllowed").GetBoolean(), Is.False);
            Assert.That(tokenAfterSwitch.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(directorRevokes.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
            Assert.That(wrongOwner.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        });
    }

    private Task<BrowserClient> AdminAsync() =>
        CookieAuthApiTests.SignInAsync(_host, IdentityApiHost.AdminEmail, IdentityApiHost.AdminPassword);

    private async Task<int> UserIdAsync(string email)
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Users
            .Where(x => x.Email == email).Select(x => x.Id).SingleAsync();
    }

    private async Task SetCliAccessAsync(int user, bool allowed)
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Users.Where(x => x.Id == user)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.CliAccessAllowed, allowed));
    }
}
