using Shipping.Api.Endpoints.Settings.GetShippingStatus;

namespace Shipping.Api.Endpoints.Settings;

/// <summary>«Адміністрування → Нова пошта» (SHP-001 R-09), page access:nova-poshta-settings.</summary>
internal static class SettingsEndpoints
{
    public static IEndpointRouteBuilder MapShippingSettingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/shipping/settings").WithTags("Shipping")
            .RequireAuthorization(ShippingAccess.Settings);
        GetShippingStatusEndpoint.Map(group);
        return app;
    }
}
