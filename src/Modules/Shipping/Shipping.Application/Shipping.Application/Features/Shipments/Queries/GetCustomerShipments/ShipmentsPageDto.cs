using Shipping.Application.Features.Shipments.Shared.Reading;

namespace Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;

/// <summary>A page of shipments; <paramref name="Connected"/> says whether statuses come from Nova Poshta.</summary>
public sealed record ShipmentsPageDto(IReadOnlyList<ShipmentDto> Items, int Page, int PageSize, int Total, bool Connected);
