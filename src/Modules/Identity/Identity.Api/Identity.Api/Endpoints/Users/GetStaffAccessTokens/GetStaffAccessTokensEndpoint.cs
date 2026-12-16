using Identity.Api.Endpoints.AccessTokens.Shared;
using Identity.Application.Features.AccessTokens.Queries.GetStaffAccessTokens;
using Identity.Application.Security.Policies;

namespace Identity.Api.Endpoints.Users.GetStaffAccessTokens;

internal static class GetStaffAccessTokensEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{userId:int}/access-tokens", HandleAsync).WithName("getStaffAccessTokens")
            .WithSummary("List CLI access tokens of a staff account")
            .WithDescription("Director only, session cookie only. Never returns the token or its hash.")
            .Produces<IReadOnlyList<AccessTokenResponse>>()
            .RequireAuthorization(PolicyNames.Director, PolicyNames.CookieSessionOnly);

    private static async Task<IResult> HandleAsync(int userId, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetStaffAccessTokensQuery(userId), cancellationToken))
            .ToHttpResult(items => items.Select(AccessTokenResponse.From).ToList());
}
