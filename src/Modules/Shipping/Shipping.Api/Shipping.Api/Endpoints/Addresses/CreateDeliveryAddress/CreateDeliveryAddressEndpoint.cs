using Shipping.Application.Features.Addresses.Commands.CreateDeliveryAddress;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Api.Endpoints.Addresses.CreateDeliveryAddress;

internal static class CreateDeliveryAddressEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("customers/{customerId:guid}/addresses", HandleAsync).WithName("createDeliveryAddress")
            .RequireAccessAction(AccessActionAttribute.Create)
            .WithSummary("Add a delivery address to a client")
            .WithDescription("«Додати адресу» on the client card tab «Відправки» (SHP-001 R-01), page access:shipments, " +
                             "action create. The client's first address becomes the default; at most 20 addresses " +
                             "(409). 404 when there is no such active client. `requestId` is new for every form: a " +
                             "repeat returns the first address (200), the same id with other data answers 409.")
            .Produces<DeliveryAddressDto>(StatusCodes.Status201Created)
            .Produces<DeliveryAddressDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, CreateDeliveryAddressRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CreateDeliveryAddressCommand(customerId, request.ToInput(), request.RequestId),
            cancellationToken);
        return result.Status == ResultStatus.Created
            ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
            : result.ToHttpResult();
    }
}
