using Correspondence.Api.Endpoints.Shared;
using Correspondence.Application.Features.Letters.Queries.GetCardLetters;
using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Api.Endpoints.Letters.GetCustomerLetters;

internal static class GetCustomerLettersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("customers/{customerId:guid}/letters", HandleAsync).WithName("getCustomerLetters")
            .WithSummary("A page of a client's letters, newest first")
            .WithDescription("Client card tab «Листування» (MAIL-001 R-06), page access:correspondence and access to the client card. " +
                             "Letters of every e-mail of the client's contacts and of the leads that became this client, and " +
                             "letters attached by hand. direction: all (default), incoming or outgoing. hasAddresses and " +
                             "connected explain an empty list.")
            .Produces<CardLettersDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(
        Guid customerId,
        ClaimsPrincipal user,
        [FromServices] ISender sender,
        CancellationToken cancellationToken,
        string? direction = null,
        int page = 1,
        int pageSize = GetCardLettersQuery.DefaultPageSize) =>
        (await sender.Send(new GetCardLettersQuery(new CardTarget(customerId, null), StaffClaims.Reader(user),
            LetterDirectionQuery.Read(direction), page, pageSize), cancellationToken)).ToHttpResult();
}
