using Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;

namespace Identity.Api.Endpoints.AccessTokens.CreateMyAccessToken;

internal static class CreateMyAccessTokenEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync).WithName("createMyAccessToken")
            .WithSummary("Create a CLI access token")
            .WithDescription("Session cookie only (a token gets 401). Needs CLI access, which the director turns on in «Користувачі» (403 otherwise). Lifetime 7, 30 or 90 days (30 when empty); at most 5 active tokens (409). The token is returned once and never again. Rate-limited by the AuthLogin policy.")
            .Produces<CreatedAccessTokenResponse>(StatusCodes.Status201Created)
            .RequireRateLimiting("AuthLogin");

    private static async Task<IResult> HandleAsync(CreateAccessTokenRequest request, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new CreateAccessTokenCommand(request.Name, request.LifetimeDays), cancellationToken))
            .ToCreatedHttpResult(CreatedAccessTokenResponse.From);
}

public sealed record CreateAccessTokenRequest(string Name, int? LifetimeDays);

/// <summary>The only answer that holds the token: the person copies it now, the server keeps only its hash.</summary>
public sealed record CreatedAccessTokenResponse(Guid Id, string Name, string Token, string Prefix, DateTimeOffset ExpiresAt)
{
    public static CreatedAccessTokenResponse From(CreatedAccessToken created) =>
        new(created.Id, created.Name, created.Token, created.Prefix, created.ExpiresAt);
}
