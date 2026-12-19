using Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;

namespace Shipping.Api.Endpoints.Shipments.GetCustomerShipments;

internal static class GetCustomerShipmentsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("customers/{customerId:guid}/shipments", HandleAsync).WithName("getCustomerShipments")
            .WithSummary("A page of a client's shipments, the latest sent first")
            .WithDescription("Client card tab «Відправки» (SHP-001 R-05), page access:shipments. filter: all (default), " +
                             "active (not received, returned or deleted) or received. connected is false while the " +
                             "Nova Poshta key is not set: statuses are then not refreshed. 404 when there is no such client.")
            .Produces<ShipmentsPageDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(
        Guid customerId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken,
        string? filter = null,
        int page = 1,
        int pageSize = GetCustomerShipmentsQuery.DefaultPageSize) =>
        (await sender.Send(new GetCustomerShipmentsQuery(customerId, Filter(filter), page, pageSize), cancellationToken))
        .ToHttpResult();

    /// <summary>The filter by name; an unknown name fails the validator with its Ukrainian message.</summary>
    private static ShipmentFilter Filter(string? filter) => filter?.Trim().ToLowerInvariant() switch
    {
        null or "" or "all" => ShipmentFilter.All,
        "active" => ShipmentFilter.Active,
        "received" => ShipmentFilter.Received,
        _ => (ShipmentFilter)(-1)
    };
}
