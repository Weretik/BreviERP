using Identity.Api.Endpoints.AccessTokens.Shared;
using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

namespace Identity.Api.Endpoints.AccessTokens.GetMyAccessTokens;

internal static class GetMyAccessTokensEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getMyAccessTokens")
            .WithSummary("List own CLI access tokens")
            .WithDescription("«Мій кабінет → Токени CLI». Session cookie only (a token gets 401). Newest first; revoked and expired tokens are listed too. Never returns the token or its hash.")
            .Produces<IReadOnlyList<AccessTokenResponse>>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetMyAccessTokensQuery(), cancellationToken))
            .ToHttpResult(items => items.Select(AccessTokenResponse.From).ToList());
}
