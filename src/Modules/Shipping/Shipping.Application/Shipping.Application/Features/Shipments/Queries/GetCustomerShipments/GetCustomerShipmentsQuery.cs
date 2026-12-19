using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;

/// <summary>A page of a client's shipments, the latest sent first (SHP-001 R-06).</summary>
public sealed record GetCustomerShipmentsQuery(
    Guid CustomerId,
    ShipmentFilter Filter = ShipmentFilter.All,
    int Page = 1,
    int PageSize = GetCustomerShipmentsQuery.DefaultPageSize) : IQuery<Result<ShipmentsPageDto>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
