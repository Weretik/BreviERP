using BuildingBlocks.Application.Validation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shipping.Api.Endpoints.Addresses;
using Shipping.Api.Endpoints.Settings;
using Shipping.Api.Endpoints.Shipments;
using Shipping.Application;
using Shipping.Infrastructure.DependencyInjection;

namespace Shipping.Api.DependencyInjection;

public static class ShippingModuleExtensions
{
    /// <summary>Registers «Відправки» (SHP-001): Application validators and Infrastructure.</summary>
    public static IServiceCollection AddShippingModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddShippingInfrastructure(configuration);
        services.AddModuleValidators(typeof(ShippingApplicationAssemblyMarker).Assembly);
        return services;
    }

    public static IEndpointRouteBuilder MapShippingEndpoints(this IEndpointRouteBuilder app) =>
        app.MapAddressEndpoints().MapShipmentEndpoints().MapShippingSettingsEndpoints();
}
