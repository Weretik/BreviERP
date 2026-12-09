using Deals.Application.Abstractions.KeepinCrm;
using Deals.Infrastructure.Adapters.Counterparties;
using Deals.Infrastructure.Integrations.KeepinCrm;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Deals.Infrastructure.DependencyInjection;

internal static class DealsKeepinCrmExtensions
{
    /// <summary>
    /// The KeepinCRM deal import (DEAL-001 D4): source, lock and the client lookup. Part of AddDealsInfrastructure;
    /// deleted with the import once KeepinCRM is switched off.
    /// </summary>
    internal static IServiceCollection AddDealsKeepinCrmImport(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<KeepinCrmDealOptions>(configuration.GetSection(KeepinCrmDealOptions.Section));
        services.AddHttpClient<IKeepinCrmAgreementSource, KeepinCrmAgreementHttpSource>(client =>
            client.Timeout = TimeSpan.FromSeconds(30));
        services.AddScoped<IKeepinCrmImportLock, KeepinCrmImportLock>();
        services.AddScoped<IKeepinCrmCustomerLookup, KeepinCrmCustomerLookup>();
        return services;
    }
}
