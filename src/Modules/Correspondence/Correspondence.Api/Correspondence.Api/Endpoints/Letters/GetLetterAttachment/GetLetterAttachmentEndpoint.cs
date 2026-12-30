using Correspondence.Api.Endpoints.Shared;
using Correspondence.Application.Features.Letters.Queries.GetCardLetterFile;
using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Api.Endpoints.Letters.GetLetterAttachment;

internal static class GetLetterAttachmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("letters/{id:guid}/attachments/{partId}", HandleAsync).WithName("getLetterAttachment")
            .RequireRateLimiting("Upload")
            .WithSummary("Download a file of a letter of a client or lead card")
            .WithDescription("Reads the file from Gmail at this moment (MAIL-001 R-15). Exactly one of customerId and leadId " +
                             "is required. 404 when the card does not show the letter or it is gone from Gmail; 503 when " +
                             "its mailbox is disconnected or Gmail does not answer.")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync(Guid id, string partId, ClaimsPrincipal user, HttpResponse response,
        [FromServices] ISender sender, CancellationToken cancellationToken, Guid? customerId = null, long? leadId = null) =>
        (await sender.Send(new GetCardLetterFileQuery(id, partId, new CardTarget(customerId, leadId),
            StaffClaims.Reader(user)), cancellationToken)).ToFileResult(response);
}
