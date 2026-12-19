using Shipping.Application.Features.Shipments.Commands.UpdateShipment;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Api.Endpoints.Shipments.UpdateShipment;

internal static class UpdateShipmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("shipments/{id:guid}", HandleAsync).WithName("updateShipment")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Change a shipment")
            .WithDescription("SHP-001 R-04, page access:shipments, action edit. A received shipment cannot be changed " +
                             "(409); a new waybill number clears the status until Nova Poshta is asked again.")
            .Produces<ShipmentDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, UpdateShipmentRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new UpdateShipmentCommand(id, request.ToInput()), cancellationToken)).ToHttpResult();
}
