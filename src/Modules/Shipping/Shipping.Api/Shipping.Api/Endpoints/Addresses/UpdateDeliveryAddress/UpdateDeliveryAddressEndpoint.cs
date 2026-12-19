using Shipping.Application.Features.Addresses.Commands.UpdateDeliveryAddress;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Api.Endpoints.Addresses.UpdateDeliveryAddress;

internal static class UpdateDeliveryAddressEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("addresses/{id:guid}", HandleAsync).WithName("updateDeliveryAddress")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Change a delivery address")
            .WithDescription("SHP-001 R-01, page access:shipments, action edit. Shipments keep their own copy of the " +
                             "address, so a change does not touch them.")
            .Produces<DeliveryAddressDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, UpdateDeliveryAddressRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new UpdateDeliveryAddressCommand(id, request.ToInput()), cancellationToken)).ToHttpResult();
}
