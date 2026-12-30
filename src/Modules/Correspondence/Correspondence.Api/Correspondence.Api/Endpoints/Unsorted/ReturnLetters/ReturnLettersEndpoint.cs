using Correspondence.Application.Features.Letters.Commands.ReturnLetters;

namespace Correspondence.Api.Endpoints.Unsorted.ReturnLetters;

internal static class ReturnLettersEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("return", HandleAsync).WithName("returnLetters")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Return hidden or attached letters")
            .WithDescription("MAIL-001 R-09, action edit: forgets the person's choice for up to 100 letters of the own mailbox, so they go by their addresses again.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(ReturnLettersRequest request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new ReturnLettersCommand(request.LetterIds ?? [], StaffClaims.Id(user)), cancellationToken))
        .ToNoContentHttpResult();
}
