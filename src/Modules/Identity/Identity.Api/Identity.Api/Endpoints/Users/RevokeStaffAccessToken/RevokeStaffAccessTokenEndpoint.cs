using Identity.Application.Features.AccessTokens.Commands.RevokeStaffAccessToken;
using Identity.Application.Security.Policies;

namespace Identity.Api.Endpoints.Users.RevokeStaffAccessToken;

internal static class RevokeStaffAccessTokenEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("{userId:int}/access-tokens/{tokenId:guid}", HandleAsync).WithName("revokeStaffAccessToken")
            .WithSummary("Revoke a CLI access token of a staff account")
            .WithDescription("Director only, session cookie only. The token stops working at once; revoking again answers 204. A token of another account answers 404.")
            .Produces(StatusCodes.Status204NoContent)
            .RequireAuthorization(PolicyNames.Director, PolicyNames.CookieSessionOnly);

    private static async Task<IResult> HandleAsync(int userId, Guid tokenId, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new RevokeStaffAccessTokenCommand(userId, tokenId), cancellationToken)).ToNoContentHttpResult();
}
