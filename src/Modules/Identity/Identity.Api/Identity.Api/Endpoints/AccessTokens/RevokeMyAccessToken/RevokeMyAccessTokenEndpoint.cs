using Identity.Application.Features.AccessTokens.Commands.RevokeAccessToken;

namespace Identity.Api.Endpoints.AccessTokens.RevokeMyAccessToken;

internal static class RevokeMyAccessTokenEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("{id:guid}", HandleAsync).WithName("revokeMyAccessToken")
            .WithSummary("Revoke an own CLI access token")
            .WithDescription("Session cookie only (a token gets 401). The token stops working at once. Someone else's or a missing token answers 404; revoking again answers 204.")
            .Produces(StatusCodes.Status204NoContent);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new RevokeAccessTokenCommand(id), cancellationToken)).ToNoContentHttpResult();
}
