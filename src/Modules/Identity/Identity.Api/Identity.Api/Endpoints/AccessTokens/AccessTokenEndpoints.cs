using Identity.Api.Endpoints.AccessTokens.CreateMyAccessToken;
using Identity.Api.Endpoints.AccessTokens.GetMyAccessTokens;
using Identity.Api.Endpoints.AccessTokens.RevokeMyAccessToken;
using Identity.Application.Security.Policies;

namespace Identity.Api.Endpoints.AccessTokens;

/// <summary>
/// «Мій кабінет → Токени CLI» (CLI-001, ADR-0026): the person's own personal access tokens for the admin CLI. Only the
/// browser session manages them (D7), so a token cannot make or extend tokens.
/// </summary>
internal static class AccessTokenEndpoints
{
    public static IEndpointRouteBuilder MapAccessTokenEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/profile/access-tokens")
            .RequireAuthorization(PolicyNames.OwnProfile, PolicyNames.CookieSessionOnly).WithTags("Profile");
        GetMyAccessTokensEndpoint.Map(group);
        CreateMyAccessTokenEndpoint.Map(group);
        RevokeMyAccessTokenEndpoint.Map(group);
        return app;
    }
}
