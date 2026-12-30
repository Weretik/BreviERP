using Correspondence.Application.Features.Mailboxes.Commands.DisconnectMailbox;

namespace Correspondence.Api.Endpoints.Mailbox.DisconnectMyMailbox;

internal static class DisconnectMyMailboxEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("", HandleAsync).WithName("disconnectMyMailbox")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Stop reading the own mailbox")
            .WithDescription("MAIL-001 R-10, action edit: forgets the token; the letters read before stay. A repeat changes nothing.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new DisconnectMailboxCommand(StaffClaims.Id(user)), cancellationToken)).ToNoContentHttpResult();
}
