using Shipping.Application.Features.Shipments.Commands.DeleteShipment;

namespace Shipping.Api.Endpoints.Shipments.DeleteShipment;

internal static class DeleteShipmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("shipments/{id:guid}", HandleAsync).WithName("deleteShipment")
            .RequireAccessAction(AccessActionAttribute.Delete)
            .WithSummary("Remove a shipment from the client card")
            .WithDescription("SHP-001 R-04, page access:shipments, action delete. Nothing changes at Nova Poshta. A " +
                             "repeat answers 204; 409 when someone changed it at the same moment.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteShipmentCommand(id), cancellationToken)).ToNoContentHttpResult();
}
