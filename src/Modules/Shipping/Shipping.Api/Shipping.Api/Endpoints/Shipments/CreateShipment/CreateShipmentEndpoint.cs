using Shipping.Application.Features.Shipments.Commands.CreateShipment;
using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Api.Endpoints.Shipments.CreateShipment;

internal static class CreateShipmentEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("customers/{customerId:guid}/shipments", HandleAsync).WithName("createShipment")
            .RequireAccessAction(AccessActionAttribute.Create)
            .WithSummary("Add a Nova Poshta waybill to a client")
            .WithDescription("«Додати ТТН» on the client card tab «Відправки» (SHP-001 R-03, R-04), page " +
                             "access:shipments, action create. The waybill is in the CRM once (409 when another " +
                             "shipment has it); the address must be one of this client's (400). 404 when there is no " +
                             "such active client. `requestId` is new for every form: a repeat returns the first " +
                             "shipment (200), the same id with other data answers 409. The status comes from Nova " +
                             "Poshta on «Оновити статус» or the hourly task.")
            .Produces<ShipmentDto>(StatusCodes.Status201Created)
            .Produces<ShipmentDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, CreateShipmentRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateShipmentCommand(customerId, request.ToInput(), request.RequestId),
            cancellationToken);
        return result.Status == ResultStatus.Created
            ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
            : result.ToHttpResult();
    }
}
