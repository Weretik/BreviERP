using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetter;
using Correspondence.Application.Features.Letters.Shared.Dtos;

namespace Correspondence.Api.Endpoints.Unsorted.GetUnsortedLetter;

internal static class GetUnsortedLetterEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:guid}", HandleAsync).WithName("getUnsortedLetter")
            .WithSummary("One letter of the own mailbox")
            .WithDescription("Opens a letter from «Нерозібрані листи» (MAIL-001 R-07); a letter of somebody else's mailbox is 404.")
            .Produces<LetterDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid id, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetUnsortedLetterQuery(id, StaffClaims.Id(user)), cancellationToken)).ToHttpResult();
}
