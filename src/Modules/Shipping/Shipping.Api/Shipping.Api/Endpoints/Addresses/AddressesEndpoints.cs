using Shipping.Api.Endpoints.Addresses.CreateDeliveryAddress;
using Shipping.Api.Endpoints.Addresses.DeleteDeliveryAddress;
using Shipping.Api.Endpoints.Addresses.GetCustomerAddresses;
using Shipping.Api.Endpoints.Addresses.SetDefaultDeliveryAddress;
using Shipping.Api.Endpoints.Addresses.UpdateDeliveryAddress;

namespace Shipping.Api.Endpoints.Addresses;

/// <summary>«Адреси доставки» on the client card tab «Відправки» (SHP-001 R-01, R-02), page access:shipments.</summary>
internal static class AddressesEndpoints
{
    public static IEndpointRouteBuilder MapAddressEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/shipping").WithTags("Shipping").RequireAuthorization(ShippingAccess.Shipments);
        GetCustomerAddressesEndpoint.Map(group);
        CreateDeliveryAddressEndpoint.Map(group);
        UpdateDeliveryAddressEndpoint.Map(group);
        SetDefaultDeliveryAddressEndpoint.Map(group);
        DeleteDeliveryAddressEndpoint.Map(group);
        return app;
    }
}
