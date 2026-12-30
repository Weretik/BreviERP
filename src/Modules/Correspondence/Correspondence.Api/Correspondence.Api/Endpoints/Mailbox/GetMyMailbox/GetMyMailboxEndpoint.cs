using Correspondence.Application.Features.Mailboxes.Queries.GetMyMailbox;

namespace Correspondence.Api.Endpoints.Mailbox.GetMyMailbox;

internal static class GetMyMailboxEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync).WithName("getMyMailbox")
            .WithSummary("The own mailbox and how far it is read")
            .WithDescription("MAIL-001 R-10. address is null when none is connected; configured is false when the server cannot " +
                             "read mail yet; needsReconnect when Google withdrew the consent.")
            .Produces<MyMailboxDto>();

    private static async Task<IResult> HandleAsync(ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetMyMailboxQuery(StaffClaims.Id(user)), cancellationToken)).ToHttpResult();
}
