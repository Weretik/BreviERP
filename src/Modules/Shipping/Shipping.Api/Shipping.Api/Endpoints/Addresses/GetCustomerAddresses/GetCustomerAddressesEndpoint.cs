using Shipping.Application.Features.Addresses.Queries.GetCustomerAddresses;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Api.Endpoints.Addresses.GetCustomerAddresses;

internal static class GetCustomerAddressesEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("customers/{customerId:guid}/addresses", HandleAsync).WithName("getCustomerAddresses")
            .WithSummary("A client's delivery addresses, the default first")
            .WithDescription("Client card tab «Відправки» (SHP-001 R-02), page access:shipments. An archived client's " +
                             "addresses are shown too; 404 when there is no such client.")
            .Produces<IReadOnlyList<DeliveryAddressDto>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetCustomerAddressesQuery(customerId), cancellationToken)).ToHttpResult();
}
