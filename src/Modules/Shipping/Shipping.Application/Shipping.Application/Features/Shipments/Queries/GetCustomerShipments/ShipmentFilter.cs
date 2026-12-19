namespace Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;

/// <summary>«В дорозі» (not final), «Отримані» or all shipments of a client (SHP-001 R-06).</summary>
public enum ShipmentFilter
{
    All = 0,
    Active = 1,
    Received = 2
}
