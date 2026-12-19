using Shipping.Api.Endpoints.Shipments.CreateShipment;
using Shipping.Api.Endpoints.Shipments.DeleteShipment;
using Shipping.Api.Endpoints.Shipments.GetCustomerShipments;
using Shipping.Api.Endpoints.Shipments.RefreshShipmentStatus;
using Shipping.Api.Endpoints.Shipments.UpdateShipment;

namespace Shipping.Api.Endpoints.Shipments;

/// <summary>Waybills on the client card tab «Відправки» (SHP-001 R-03..R-06), page access:shipments.</summary>
internal static class ShipmentsEndpoints
{
    public static IEndpointRouteBuilder MapShipmentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/shipping").WithTags("Shipping").RequireAuthorization(ShippingAccess.Shipments);
        GetCustomerShipmentsEndpoint.Map(group);
        CreateShipmentEndpoint.Map(group);
        UpdateShipmentEndpoint.Map(group);
        DeleteShipmentEndpoint.Map(group);
        RefreshShipmentStatusEndpoint.Map(group);
        return app;
    }
}
