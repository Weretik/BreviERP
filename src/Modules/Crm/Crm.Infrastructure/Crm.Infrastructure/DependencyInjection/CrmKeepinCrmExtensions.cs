using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Crm.Infrastructure.Integrations.KeepinCrm;
using Crm.Infrastructure.Integrations.KeepinCrm.Tasks;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Abstractions.Leads;

namespace Crm.Infrastructure.DependencyInjection;

internal static class CrmKeepinCrmExtensions
{
    /// <summary>
    /// The KeepinCRM lead source (LEAD-001 R-16) on the shared "KeepinCrm" section; part of AddCrmInfrastructure. The
    /// client and supplier syncs live in Counterparties with their own HTTP code.
    /// </summary>
    internal static IServiceCollection AddCrmKeepinCrmSync(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<KeepinCrmLeadOptions>(configuration.GetSection(KeepinCrmLeadOptions.Section));
        services.AddHttpClient<IKeepinCrmLeadSource, KeepinCrmLeadHttpSource>(client => client.Timeout = TimeSpan.FromSeconds(30));
        return services.AddCrmKeepinCrmTaskImport(configuration);
    }

    /// <summary>
    /// The KeepinCRM task import (TSK-002 D4): source, lock and client links. Deleted with the import once KeepinCRM is
    /// switched off.
    /// </summary>
    private static IServiceCollection AddCrmKeepinCrmTaskImport(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<KeepinCrmTaskOptions>(configuration.GetSection(KeepinCrmTaskOptions.Section));
        services.AddHttpClient<IKeepinCrmTaskSource, KeepinCrmTaskHttpSource>(client =>
            client.Timeout = TimeSpan.FromSeconds(30));
        services.AddScoped<IKeepinCrmTaskImportLock, KeepinCrmTaskImportLock>();
        services.AddScoped<IKeepinCrmTaskLinks, KeepinCrmTaskLinks>();
        return services;
    }
}
