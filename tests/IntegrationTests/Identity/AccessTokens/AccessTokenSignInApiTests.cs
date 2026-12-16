using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Domain.Identifiers.People;
using Identity.Application.Abstractions.AccessTokens;
using Identity.Domain.AccessTokens;
using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Identity.AccessTokens;

/// <summary>
/// Sign-in with a personal access token on the real pipeline and PostgreSQL (CLI-001 SC-03, SC-05, SC-06, SC-10; D6,
/// D8): the same claims as a cookie, one plain 401 for every refused token, no CSRF header needed.
/// </summary>
[NonParallelizable]
public sealed class AccessTokenSignInApiTests
{
    private IdentityApiHost _host = null!;
    private int _adminId;

    [OneTimeSetUp]
    public async Task StartHost()
    {
        _host = await IdentityApiHost.CreateAsync();
        await using var scope = _host.App.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
        _adminId = await db.Users.Where(x => x.Email == IdentityApiHost.AdminEmail).Select(x => x.Id).SingleAsync();
    }

    [OneTimeTearDown]
    public async Task StopHost() => await _host.DisposeAsync();

    [SetUp]
    public Task GiveAdminCliAccess() => SetCliAccessAsync(_adminId, true);

    [Test]
    public async Task A_working_token_signs_in_as_its_owner()
    {
        using var cli = _host.CreateTokenClient(await IssueAsync(_adminId));

        var me = await cli.GetAsync("/api/auth/session/me");

        Assert.That(me.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await me.Content.ReadFromJsonAsync<JsonElement>();
        Assert.That(body.GetProperty("email").GetString(), Is.EqualTo(IdentityApiHost.AdminEmail));
    }

    [Test]
    public async Task A_token_changes_data_without_a_csrf_header()
    {
        using var cli = _host.CreateTokenClient(await IssueAsync(_adminId));

        var rename = await cli.PutAsJsonAsync("/api/profile/name", new { fullName = "Test Admin" });

        Assert.That(rename.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
    }

    [TestCase("brv_not-a-real-token")]
    [TestCase("brv_AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public async Task A_malformed_or_unknown_token_gets_401(string token)
    {
        using var cli = _host.CreateTokenClient(token);

        var me = await cli.GetAsync("/api/auth/session/me");

        Assert.That(me.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task An_expired_token_gets_401()
    {
        using var cli = _host.CreateTokenClient(await IssueAsync(_adminId, createdAt: DateTimeOffset.UtcNow.AddDays(-8)));

        Assert.That((await cli.GetAsync("/api/auth/session/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task A_revoked_token_gets_401()
    {
        var token = await IssueAsync(_adminId);
        await using (var scope = _host.App.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
            var hash = Hash(token);
            (await db.AccessTokens.SingleAsync(x => x.Hash == hash)).Revoke(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        using var cli = _host.CreateTokenClient(token);

        Assert.That((await cli.GetAsync("/api/auth/session/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Taking_cli_access_away_stops_every_token_of_the_person()
    {
        using var cli = _host.CreateTokenClient(await IssueAsync(_adminId));
        await SetCliAccessAsync(_adminId, false);

        Assert.That((await cli.GetAsync("/api/auth/session/me")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Use_is_noted_once_an_hour()
    {
        var token = await IssueAsync(_adminId);
        using var cli = _host.CreateTokenClient(token);

        await cli.GetAsync("/api/auth/session/me");
        var first = await LastUsedAsync(token);
        await cli.GetAsync("/api/auth/session/me");
        var second = await LastUsedAsync(token);

        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.EqualTo(first));
        });
    }

    private async Task<string> IssueAsync(int owner, DateTimeOffset? createdAt = null)
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        var generated = scope.ServiceProvider.GetRequiredService<IAccessTokenGenerator>().Generate();
        var token = AccessToken.Create(new UserId(owner), "Тест", generated.Hash, generated.Prefix,
            AccessTokenLifetime.FromDays(7).Value, activeTokens: 0, createdAt ?? DateTimeOffset.UtcNow).Value;
        var db = scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>();
        db.AccessTokens.Add(token);
        await db.SaveChangesAsync();
        return generated.Token;
    }

    private async Task SetCliAccessAsync(int user, bool allowed)
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().Users.Where(x => x.Id == user)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.CliAccessAllowed, allowed));
    }

    private async Task<DateTimeOffset?> LastUsedAsync(string token)
    {
        await using var scope = _host.App.Services.CreateAsyncScope();
        var hash = Hash(token);
        return await scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>().AccessTokens.AsNoTracking()
            .Where(x => x.Hash == hash).Select(x => x.LastUsedAt).SingleAsync();
    }

    private static AccessTokenHash Hash(string token) =>
        AccessTokenHash.From(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(token)))).Value;
}
