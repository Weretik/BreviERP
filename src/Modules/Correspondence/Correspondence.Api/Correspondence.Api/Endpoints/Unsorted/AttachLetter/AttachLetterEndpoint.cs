using Correspondence.Application.Features.Letters.Commands.AttachLetter;
using Correspondence.Application.Features.Letters.Shared.Cards;

namespace Correspondence.Api.Endpoints.Unsorted.AttachLetter;

internal static class AttachLetterEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("{id:guid}/attach", HandleAsync).WithName("attachLetter")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Put a letter into a client or lead card")
            .WithDescription("MAIL-001 R-09, action edit. Only the owner of a mailbox that has the letter; exactly one of " +
                             "customerId (an active client) and leadId. Repeating the same choice changes nothing.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, AttachLetterRequest request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new AttachLetterCommand(id, new CardTarget(request.CustomerId, request.LeadId),
            StaffClaims.Id(user)), cancellationToken)).ToNoContentHttpResult();
}
