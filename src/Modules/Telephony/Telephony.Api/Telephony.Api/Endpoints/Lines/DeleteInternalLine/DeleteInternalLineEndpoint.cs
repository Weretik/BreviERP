using Telephony.Application.Features.Lines.Commands.DeleteInternalLine;

namespace Telephony.Api.Endpoints.Lines.DeleteInternalLine;

internal static class DeleteInternalLineEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("{id:guid}", HandleAsync).WithName("deleteInternalLine")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Untie an internal number")
            .WithDescription("«Телефонія Binotel» (TEL-001 R-09), page access:telephony-settings, action edit. Calls of " +
                             "the number show Binotel's employee name again.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteInternalLineCommand(id), cancellationToken)).ToNoContentHttpResult();
}
