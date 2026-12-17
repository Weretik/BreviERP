using System.Text.Encodings.Web;
using BuildingBlocks.Domain.Identifiers.People;
using Identity.Application.Abstractions.AccessTokens;
using Identity.Infrastructure.Persistence.Configurations.Users;

namespace Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

/// <summary>
/// Signs a request in with <c>Authorization: Bearer brv_…</c> (CLI-001, ADR-0026). It builds the same claims as a
/// cookie sign-in, so every <c>access:&lt;page&gt;</c> policy works unchanged. Any failure is one plain 401 that never
/// says why (SC-05).
/// </summary>
internal sealed class AccessTokenAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    AccessTokenSignIn tokens,
    ICliAccess cliAccess,
    UserManager<AppUser> users,
    IUserClaimsPrincipalFactory<AppUser> claims,
    TimeProvider time)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    private const string BearerPrefix = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(BearerPrefix, StringComparison.Ordinal)) return AuthenticateResult.NoResult();
        var token = header[BearerPrefix.Length..].Trim();
        if (!AccessTokenFormat.IsWellFormed(token)) return Refused();

        var now = time.GetUtcNow();
        var cancel = Context.RequestAborted;
        if (await tokens.FindActiveAsync(AccessTokenFormat.HashOf(token), now, cancel) is not { } found) return Refused();

        var user = await users.FindByIdAsync(found.Owner.Value.ToString(CultureInfo.InvariantCulture));
        if (user is null || await users.IsLockedOutAsync(user)) return Refused();
        if (!await cliAccess.AllowsAsync(new UserId(user.Id), cancel)) return Refused();

        var principal = await claims.CreateAsync(user);
        var identity = (ClaimsIdentity)principal.Identity!;
        identity.AddClaim(new Claim(AccessTokenDefaults.AuthMethodClaim, AccessTokenDefaults.AuthMethodToken));
        identity.AddClaim(new Claim(AccessTokenDefaults.TokenIdClaim, found.Id.Value.ToString()));

        await tokens.MarkUsedAsync(found.Id, now, cancel);
        Logger.LogDebug("Access token {TokenId} signed in user {UserId}", found.Id.Value, user.Id);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }

    private static AuthenticateResult Refused() => AuthenticateResult.Fail("Invalid access token.");
}
