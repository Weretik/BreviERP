using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Infrastructure.Adapters.Identity;
using ActivityLog.Contracts.Activity;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.DomainEvents;
using BuildingBlocks.Infrastructure.Outbox;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Infrastructure.Adapters.Media;
using Counterparties.Infrastructure.Persistence.Repositories.CustomerFiles;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Features.Activity.EventHandlers;
using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.Emails;
using Counterparties.Contracts.Customers.Leads;
using Counterparties.Contracts.Customers.LegalEntities;
using Counterparties.Contracts.Suppliers;
using Counterparties.Infrastructure.Contracts.Customers;
using Counterparties.Infrastructure.Contracts.Suppliers;
using Counterparties.Infrastructure.Persistence;
using Counterparties.Infrastructure.Persistence.Repositories;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Counterparties.Infrastructure.Persistence.Repositories.CustomerTimeline;
using Counterparties.Infrastructure.Persistence.Seeding.Suppliers;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Counterparties.Infrastructure.DependencyInjection;

public static class CounterpartiesInfrastructureExtensions
{
    /// <summary>
    /// DbContext of schema <c>counterparties</c>, its migrator, the KeepinCRM syncs and the Contracts for other modules.
    /// Register it after Crm and Reference: its first migration copies clients and suppliers from their schemas.
    /// </summary>
    public static IServiceCollection AddCounterpartiesInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDomainEvents();
        services.AddScoped<IActivityDescriber, CustomerActivity>();
        services.AddScoped<IActivityDescriber, SupplierActivity>();
        services.AddDbContext<CounterpartiesDbContext>((provider, options) => options
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", CounterpartiesDbContext.Schema))
            .AddDomainEvents(provider));
        services.AddScoped<IDatabaseMigrator, DbMigrator<CounterpartiesDbContext>>();
        services.AddOutbox<CounterpartiesDbContext>();
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICustomerReadRepository, CustomerReadRepository>();
        services.AddScoped<ICustomerMutationStore, CustomerMutationStore>();
        services.AddScoped<ICustomerHistoryReadRepository, CustomerHistoryReadRepository>();
        services.AddScoped<ICustomerNoteReadRepository, CustomerNoteReadRepository>();
        services.AddScoped<ICustomerFileStore, CustomerFileStore>();
        services.AddScoped<ICustomerFileReadRepository, CustomerFileReadRepository>();
        services.AddScoped<ICustomerFileStorage, CustomerFileStorage>();
        services.AddScoped<ICustomerStaffLookup, CustomerStaffLookup>();
        services.AddScoped<CustomerResponsibleChoice>();
        services.AddScoped<SupplierRepository>();
        services.AddScoped<ISupplierRepository>(provider => provider.GetRequiredService<SupplierRepository>());
        services.AddScoped<ISupplierReadRepository>(provider => provider.GetRequiredService<SupplierRepository>());
        services.AddCounterpartiesKeepinCrmSync(configuration);
        services.AddScoped<ISeeder, SupplierSeeder>();

        // Counterparties.Contracts for other modules (ADR-0006).
        services.AddScoped<ICustomerDirectory, CustomerDirectory>();
        services.AddScoped<ICustomerLegalEntityDirectory, CustomerLegalEntityDirectory>();
        services.AddScoped<ICustomerEmailDirectory, CustomerEmailDirectory>();
        services.AddScoped<ILeadCustomerIntake, LeadCustomerIntake>();
        services.AddScoped<ISupplierDirectory, SupplierDirectory>();
        services.AddScoped<ISupplierRegistry, SupplierRegistry>();
        return services;
    }
}
