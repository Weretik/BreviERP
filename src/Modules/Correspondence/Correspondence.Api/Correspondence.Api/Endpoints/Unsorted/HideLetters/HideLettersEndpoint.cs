using Correspondence.Application.Features.Letters.Commands.HideLetters;

namespace Correspondence.Api.Endpoints.Unsorted.HideLetters;

internal static class HideLettersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("hide", HandleAsync).WithName("hideLetters")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Hide letters that are nobody's")
            .WithDescription("MAIL-001 R-09, action edit: up to 100 letters of the own mailbox leave «Нерозібрані листи». Nothing is deleted. 409 when one of them is attached to a card.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(HideLettersRequest request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new HideLettersCommand(request.LetterIds ?? [], StaffClaims.Id(user)), cancellationToken))
        .ToNoContentHttpResult();
}
