using Correspondence.Api.Endpoints.Shared;
using Correspondence.Application.Features.Letters.Queries.GetUnsortedLetterFile;

namespace Correspondence.Api.Endpoints.Unsorted.GetUnsortedLetterAttachment;

internal static class GetUnsortedLetterAttachmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("{id:guid}/attachments/{partId}", HandleAsync).WithName("getUnsortedLetterAttachment")
            .RequireRateLimiting("Upload")
            .WithSummary("Download a file of a letter of the own mailbox")
            .WithDescription("Reads the file from Gmail at this moment (MAIL-001 R-15); a letter of somebody else's mailbox is " +
                             "404; 503 when the mailbox is disconnected or Gmail does not answer.")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync(Guid id, string partId, ClaimsPrincipal user, HttpResponse response,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetUnsortedLetterFileQuery(id, partId, StaffClaims.Id(user)), cancellationToken))
        .ToFileResult(response);
}
