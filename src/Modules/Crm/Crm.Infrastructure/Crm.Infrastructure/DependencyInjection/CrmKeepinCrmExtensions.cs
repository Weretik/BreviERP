using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Crm.Infrastructure.Integrations.KeepinCrm;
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
        return services;
    }
}
