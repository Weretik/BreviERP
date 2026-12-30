using Correspondence.Application.Features.Letters.Queries.GetCardLetter;
using Correspondence.Application.Features.Letters.Shared.Cards;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Api.Endpoints.Letters.GetLetter;

internal static class GetLetterEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("letters/{id:guid}", HandleAsync).WithName("getLetter")
            .WithSummary("One letter of a client or lead card")
            .WithDescription("Opens a letter from the card it is shown in (MAIL-001 R-07): exactly one of customerId and " +
                             "leadId is required, and a letter that card does not show is 404. body is plain text.")
            .Produces<LetterDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid id, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken, Guid? customerId = null, long? leadId = null) =>
        (await sender.Send(new GetCardLetterQuery(id, new CardTarget(customerId, leadId), StaffClaims.Reader(user)),
            cancellationToken)).ToHttpResult();
}
