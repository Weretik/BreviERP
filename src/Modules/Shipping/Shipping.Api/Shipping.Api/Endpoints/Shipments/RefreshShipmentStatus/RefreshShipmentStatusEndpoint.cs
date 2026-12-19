using Shipping.Application.Features.Shipments.Shared.Reading;
using Shipping.Application.Features.Tracking.Commands.RefreshShipmentStatus;

namespace Shipping.Api.Endpoints.Shipments.RefreshShipmentStatus;

internal static class RefreshShipmentStatusEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("shipments/{id:guid}/refresh", HandleAsync).WithName("refreshShipmentStatus")
            .RequireAccessAction(AccessActionAttribute.View)
            .RequireRateLimiting("HeavyOperation")
            .WithSummary("Ask Nova Poshta for a shipment's status now")
            .WithDescription("«Оновити статус» (SHP-001 R-06), page access:shipments. Reads the status of the waybill " +
                             "from Nova Poshta with the recipient's phone and saves it; nothing changes at Nova Poshta. " +
                             "503 when the Nova Poshta key is not set or Nova Poshta fails. Rate limited: it calls an " +
                             "outside service.")
            .Produces<ShipmentDto>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new RefreshShipmentStatusCommand(id), cancellationToken)).ToHttpResult();
}
