using Shipping.Application.Features.Addresses.Commands.SetDefaultDeliveryAddress;

namespace Shipping.Api.Endpoints.Addresses.SetDefaultDeliveryAddress;

internal static class SetDefaultDeliveryAddressEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPost("addresses/{id:guid}/default", HandleAsync).WithName("setDefaultDeliveryAddress")
            .RequireAccessAction(AccessActionAttribute.Edit)
            .WithSummary("Make an address the client's default")
            .WithDescription("«Основна» (SHP-001 R-02), page access:shipments, action edit. The client keeps one " +
                             "default address; a repeat changes nothing.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid id, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new SetDefaultDeliveryAddressCommand(id), cancellationToken)).ToNoContentHttpResult();
}
