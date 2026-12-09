using BuildingBlocks.Infrastructure.KeepinCrm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Crm.Infrastructure.Adapters.Counterparties;
using Crm.Infrastructure.Integrations.KeepinCrm;
using Crm.Infrastructure.Integrations.KeepinCrm.Tasks;
using Crm.Infrastructure.Persistence.Repositories;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Abstractions.Leads;

namespace Crm.Infrastructure.DependencyInjection;

internal static class CrmKeepinCrmExtensions
{
    /// <summary>
    /// The KeepinCRM lead source (LEAD-001 R-16) on the shared KeepinCRM page client and read lock; part of
    /// AddCrmInfrastructure. The client and supplier syncs live in Counterparties on the same shared client.
    /// </summary>
    internal static IServiceCollection AddCrmKeepinCrmSync(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddKeepinCrmReading(configuration);
        services.Configure<KeepinCrmLeadOptions>(configuration.GetSection(KeepinCrmLeadOptions.Section));
        services.AddTransient<IKeepinCrmLeadSource, KeepinCrmLeadHttpSource>();
        return services.AddCrmKeepinCrmTaskImport(configuration);
    }

    /// <summary>
    /// The KeepinCRM task import (TSK-002 D4): source, and the client and lead links. Deleted with the import once
    /// KeepinCRM is switched off.
    /// </summary>
    private static IServiceCollection AddCrmKeepinCrmTaskImport(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<KeepinCrmTaskOptions>(configuration.GetSection(KeepinCrmTaskOptions.Section));
        services.AddTransient<IKeepinCrmTaskSource, KeepinCrmTaskHttpSource>();
        services.AddScoped<IKeepinCrmTaskCustomerLinks, KeepinCrmTaskCustomerLinks>();
        services.AddScoped<IKeepinCrmTaskLeadLinks, KeepinCrmTaskLeadLinks>();
        return services;
    }
}
