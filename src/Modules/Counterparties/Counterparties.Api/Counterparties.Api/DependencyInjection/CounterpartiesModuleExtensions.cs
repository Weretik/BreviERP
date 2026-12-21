using BuildingBlocks.Application.Validation;
using Counterparties.Api.Endpoints.CustomerNames;
using Counterparties.Api.Endpoints.Customers;
using Counterparties.Api.Endpoints.Suppliers;
using Counterparties.Application;
using Counterparties.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Counterparties.Api.DependencyInjection;

public static class CounterpartiesModuleExtensions
{
    /// <summary>Registers the Counterparties module: Application, Infrastructure, and its Contracts implementations.</summary>
    public static IServiceCollection AddCounterpartiesModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCounterpartiesInfrastructure(configuration);
        services.AddModuleValidators(typeof(CounterpartiesApplicationAssemblyMarker).Assembly);
        return services;
    }

    /// <summary>Maps the Counterparties module's HTTP endpoints.</summary>
    public static IEndpointRouteBuilder MapCounterpartiesEndpoints(this IEndpointRouteBuilder app) =>
        app.MapCustomerContactsEndpoints().MapCustomerFilesEndpoints().MapCustomerNamesEndpoints().MapCustomersEndpoints().MapSuppliersEndpoints();
}
