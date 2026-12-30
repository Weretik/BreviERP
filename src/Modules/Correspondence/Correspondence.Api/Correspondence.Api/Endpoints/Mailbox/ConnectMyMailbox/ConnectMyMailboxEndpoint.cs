using Correspondence.Application.Features.Mailboxes.Commands.StartMailboxConnect;

namespace Correspondence.Api.Endpoints.Mailbox.ConnectMyMailbox;

internal static class ConnectMyMailboxEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("connect", HandleAsync).WithName("connectMyMailbox")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("«Підключити пошту»: Google's consent page for reading")
            .WithDescription("MAIL-001 R-11, action edit. The admin opens consentUrl in the same tab; Google returns to the " +
                             "callback, which goes back to «Нерозібрані листи» with gmail=connected or gmail=error&reason=… " +
                             "409 when the server has no Google client.")
            .Produces<StartMailboxConnectResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new StartMailboxConnectCommand(StaffClaims.Id(user)), cancellationToken)).ToHttpResult();
}
