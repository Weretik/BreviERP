using BuildingBlocks.Application.Validation;
using Deals.Api.Endpoints.Deals;
using Deals.Api.Endpoints.Sales;
using Deals.Application;
using Deals.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Deals.Api.DependencyInjection;

public static class DealsModuleExtensions
{
    /// <summary>Registers «Угоди» (DEAL-001): Application validators and Infrastructure.</summary>
    public static IServiceCollection AddDealsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDealsInfrastructure(configuration);
        services.AddModuleValidators(typeof(DealsApplicationAssemblyMarker).Assembly);
        return services;
    }

    public static IEndpointRouteBuilder MapDealsEndpoints(this IEndpointRouteBuilder app) =>
        app.MapDealEndpoints().MapSalesEndpoints();
}
