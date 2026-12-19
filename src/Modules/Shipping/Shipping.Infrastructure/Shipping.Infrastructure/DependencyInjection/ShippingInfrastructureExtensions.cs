using ActivityLog.Contracts.Activity;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.DomainEvents;
using BuildingBlocks.Infrastructure.Outbox;
using Counterparties.Contracts.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shipping.Application.Abstractions;
using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Application.Features.Activity.EventHandlers;
using Shipping.Infrastructure.Adapters.Counterparties;
using Shipping.Infrastructure.Integrations.NovaPoshta;
using Shipping.Infrastructure.Persistence;
using Shipping.Infrastructure.Persistence.Repositories;

namespace Shipping.Infrastructure.DependencyInjection;

public static class ShippingInfrastructureExtensions
{
    /// <summary>
    /// DbContext of schema <c>shipping</c> with domain events and outbox, migrator, repositories, the Nova Poshta client
    /// (off without a key, D3), the «Журнал дій» describers and the adapters to Counterparties.
    /// </summary>
    public static IServiceCollection AddShippingInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDomainEvents();
        services.AddScoped<IActivityDescriber, AddressActivity>();
        services.AddScoped<IActivityDescriber, ShipmentActivity>();
        services.AddDbContext<ShippingDbContext>((provider, options) => options
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ShippingDbContext.Schema))
            .AddDomainEvents(provider));
        services.AddScoped<IShippingDbContext>(sp => sp.GetRequiredService<ShippingDbContext>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<ShippingDbContext>>();
        services.AddScoped<IAddressBookRepository, AddressBookRepository>();
        services.AddScoped<IShipmentRepository, ShipmentRepository>();
        services.AddScoped<ITrackingSyncRepository, TrackingSyncRepository>();
        services.AddOutbox<ShippingDbContext>();
        services.TryAddSingleton(TimeProvider.System);

        services.Configure<NovaPoshtaOptions>(configuration.GetSection(NovaPoshtaOptions.Section));
        services.AddSingleton<INovaPoshtaSettings, NovaPoshtaSettings>();
        services.AddHttpClient<INovaPoshtaApi, NovaPoshtaApiClient>(client => client.Timeout = TimeSpan.FromSeconds(30));

        services.AddScoped<ICustomerLookup, CustomerLookup>();
        // The port Counterparties declares and Shipping implements (ADR-0019).
        services.AddScoped<ICustomerUsageSource, ShippingCustomerUsage>();
        return services;
    }
}
