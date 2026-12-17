using BuildingBlocks.Application.Actors;

namespace Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

/// <summary>Names of the token sign-in (CLI-001 D1, D2; ADR-0026).</summary>
public static class AccessTokenDefaults
{
    /// <summary>The scheme that checks <c>Authorization: Bearer brv_…</c>.</summary>
    public const string Scheme = "AccessToken";

    /// <summary>The default scheme: sends each request to the token scheme or to the session cookie.</summary>
    public const string SelectorScheme = "CookieOrAccessToken";

    /// <summary>How the person signed in: <c>token</c> here; a cookie session has no such claim.</summary>
    public const string AuthMethodClaim = SignInClaims.AuthMethod;

    public const string AuthMethodToken = SignInClaims.AuthMethodToken;

    /// <summary>The id of the token a request came with, for logs and the activity log.</summary>
    public const string TokenIdClaim = "token_id";
}
