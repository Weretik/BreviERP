using BuildingBlocks.Application.Validation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Telephony.Api.Endpoints.Binotel;
using Telephony.Api.Endpoints.Calls;
using Telephony.Api.Endpoints.Lines;
using Telephony.Api.Endpoints.Sync;
using Telephony.Application;
using Telephony.Infrastructure.DependencyInjection;

namespace Telephony.Api.DependencyInjection;

public static class TelephonyModuleExtensions
{
    /// <summary>Registers «Дзвінки» (TEL-001): Application validators and Infrastructure.</summary>
    public static IServiceCollection AddTelephonyModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddTelephonyInfrastructure(configuration);
        services.AddModuleValidators(typeof(TelephonyApplicationAssemblyMarker).Assembly);
        return services;
    }

    public static IEndpointRouteBuilder MapTelephonyEndpoints(this IEndpointRouteBuilder app) =>
        app.MapBinotelEndpoints().MapCallEndpoints().MapLineEndpoints().MapSyncEndpoints();
}
