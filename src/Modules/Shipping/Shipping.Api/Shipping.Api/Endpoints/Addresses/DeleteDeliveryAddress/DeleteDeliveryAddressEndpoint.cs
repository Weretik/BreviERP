using Shipping.Application.Features.Addresses.Commands.DeleteDeliveryAddress;

namespace Shipping.Api.Endpoints.Addresses.DeleteDeliveryAddress;

internal static class DeleteDeliveryAddressEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("addresses/{id:guid}", HandleAsync).WithName("deleteDeliveryAddress")
            .RequireAccessAction(AccessActionAttribute.Delete)
            .WithSummary("Remove a delivery address")
            .WithDescription("SHP-001 R-02, page access:shipments, action delete. When the default goes, the newest " +
                             "remaining address becomes the default. Shipments keep their copy. A repeat answers 204.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new DeleteDeliveryAddressCommand(id), cancellationToken)).ToNoContentHttpResult();
}
