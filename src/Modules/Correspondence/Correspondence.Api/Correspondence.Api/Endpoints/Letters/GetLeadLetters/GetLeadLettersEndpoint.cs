using Correspondence.Api.Endpoints.Shared;
using Correspondence.Application.Features.Letters.Queries.GetCardLetters;
using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Api.Endpoints.Letters.GetLeadLetters;

internal static class GetLeadLettersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("leads/{leadId:long}/letters", HandleAsync).WithName("getLeadLetters")
            .WithSummary("A page of a lead's letters, newest first")
            .WithDescription("Lead card tab «Листування» (MAIL-001 R-06), page access:correspondence. Letters of every e-mail written " +
                             "in the lead and letters attached by hand. direction: all (default), incoming or outgoing.")
            .Produces<CardLettersDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(
        long leadId,
        ClaimsPrincipal user,
        [FromServices] ISender sender,
        CancellationToken cancellationToken,
        string? direction = null,
        int page = 1,
        int pageSize = GetCardLettersQuery.DefaultPageSize) =>
        (await sender.Send(new GetCardLettersQuery(new CardTarget(null, leadId), StaffClaims.Reader(user),
            LetterDirectionQuery.Read(direction), page, pageSize), cancellationToken)).ToHttpResult();
}
