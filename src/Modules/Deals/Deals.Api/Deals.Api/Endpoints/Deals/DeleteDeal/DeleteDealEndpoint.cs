using Deals.Application.Features.Deals.Commands.DeleteDeal;

namespace Deals.Api.Endpoints.Deals.DeleteDeal;

/// <summary>«Видалити» a deal (DEAL-003 D4, R-07).</summary>
internal static class DeleteDealEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("{id:guid}", HandleAsync).WithName("deleteDeal")
            .RequireAccessAction(AccessActionAttribute.Delete)
            .WithSummary("Delete a deal")
            .WithDescription("Page access:deals, action delete (Admin by default). Hides the deal from the list, the " +
                             "card and the client card; «Оновити з KeepinCRM» does not bring it back. Records of other " +
                             "modules linked to it are not touched (read getDealLinks first to warn). `version` is the " +
                             "one the card showed: a stale one answers 409; an unknown or deleted deal 404.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, [FromQuery] int version, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteDealCommand(id, version), cancellationToken)).ToNoContentHttpResult();
}
