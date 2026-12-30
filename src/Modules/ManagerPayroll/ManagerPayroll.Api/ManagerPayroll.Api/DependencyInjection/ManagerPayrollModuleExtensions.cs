using BuildingBlocks.Application.Validation;
using ManagerPayroll.Api.Endpoints.Months;
using ManagerPayroll.Api.Endpoints.Payouts;
using ManagerPayroll.Api.Endpoints.Rates;
using ManagerPayroll.Application;
using ManagerPayroll.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ManagerPayroll.Api.DependencyInjection;

public static class ManagerPayrollModuleExtensions
{
    /// <summary>Registers «Зарплата менеджерів» (MPAY-001): Application validators and Infrastructure.</summary>
    public static IServiceCollection AddManagerPayrollModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddManagerPayrollInfrastructure(configuration);
        services.AddModuleValidators(typeof(ManagerPayrollApplicationAssemblyMarker).Assembly);
        return services;
    }

    public static IEndpointRouteBuilder MapManagerPayrollEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPayrollRateEndpoints().MapPayoutEndpoints().MapPayrollMonthEndpoints();
}
