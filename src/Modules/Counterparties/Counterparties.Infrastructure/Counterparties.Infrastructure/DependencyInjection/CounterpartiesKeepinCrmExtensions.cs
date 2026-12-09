using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Infrastructure.KeepinCrm;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Abstractions.Suppliers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Suppliers.Commands.SyncKeepinCrmSuppliers;
using Counterparties.Infrastructure.Integrations.KeepinCrm;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Clients;
using Counterparties.Infrastructure.Integrations.KeepinCrm.Suppliers;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Counterparties.Infrastructure.DependencyInjection;

internal static class CounterpartiesKeepinCrmExtensions
{
    /// <summary>
    /// KeepinCRM client and supplier sources on the shared KeepinCRM page client and read lock, the client store and
    /// both syncs; part of AddCounterpartiesInfrastructure.
    /// </summary>
    internal static IServiceCollection AddCounterpartiesKeepinCrmSync(this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddKeepinCrmReading(configuration);
        services.Configure<KeepinCrmOptions>(configuration.GetSection(KeepinCrmOptions.Section));
        services.AddTransient<IKeepinCrmClientSource, KeepinCrmClientHttpSource>();
        services.AddTransient<IKeepinCrmSupplierSource, KeepinCrmSupplierClient>();
        services.AddSingleton(provider => new KeepinCrmClientSyncSettings(
            new UserId(provider.GetRequiredService<IOptions<KeepinCrmOptions>>().Value.ClientOwnerUserId)));
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICustomerKeepinSyncStore, CustomerKeepinSyncStore>();
        services.AddScoped<KeepinCrmClientSync>();
        services.AddScoped<KeepinCrmSupplierSync>();
        return services;
    }
}
