using Counterparties.Infrastructure.DependencyInjection;
using Crm.Infrastructure.DependencyInjection;
using Deals.Infrastructure.DependencyInjection;
using Correspondence.Infrastructure.DependencyInjection;
using Telephony.Infrastructure.DependencyInjection;
using Shipping.Infrastructure.DependencyInjection;
using ManagerPayroll.Infrastructure.DependencyInjection;
using Accounting.Infrastructure.DependencyInjection;
using Catalog.Infrastructure.DependencyInjection;
using Identity.Infrastructure.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reference.Infrastructure.DependencyInjection;
using Reminders.Infrastructure.DependencyInjection;
using Scheduling.Infrastructure.DependencyInjection;
using Media.Infrastructure.DependencyInjection;
using Production.Infrastructure.DependencyInjection;
using Purchasing.Infrastructure.DependencyInjection;
using Content.Infrastructure.DependencyInjection;
using Warehouse.Infrastructure.DependencyInjection;
using Ai.Infrastructure.DependencyInjection;
using ActivityLog.Infrastructure.DependencyInjection;
using CatalogImport.Persistence;
using Microsoft.EntityFrameworkCore;
using SewingPricing.Jobs.Activation;
using BuildingBlocks.Infrastructure.Database;

namespace Host.Seed;

public static class SeedHostServicesExtensions
{
    /// <summary>Container checks for every environment: no Scoped service inside a Singleton, every registration resolves.</summary>
    public static ServiceProviderOptions ServiceProviderOptions => new() { ValidateScopes = true, ValidateOnBuild = true };

    /// <summary>
    /// The modules' Contracts implementations send queries through Mediator, so the job host registers it as Host.Api does
    /// (without the HTTP pipeline behaviours): every registration in this container must resolve.
    /// </summary>
    private static void AddSeedMediator(this IServiceCollection services) =>
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.Assemblies =
            [
                typeof(Identity.Application.IdentityApplicationAssemblyMarker).Assembly,
                typeof(Catalog.Application.CatalogApplicationAssemblyMarker).Assembly,
                typeof(Crm.Application.CrmApplicationAssemblyMarker).Assembly,
                typeof(Counterparties.Application.CounterpartiesApplicationAssemblyMarker).Assembly,
                typeof(Deals.Application.DealsApplicationAssemblyMarker).Assembly,
                typeof(Telephony.Application.TelephonyApplicationAssemblyMarker).Assembly,
                typeof(Correspondence.Application.CorrespondenceApplicationAssemblyMarker).Assembly,
                typeof(Shipping.Application.ShippingApplicationAssemblyMarker).Assembly,
                typeof(ManagerPayroll.Application.ManagerPayrollApplicationAssemblyMarker).Assembly,
                typeof(Reference.Application.ReferenceApplicationAssemblyMarker).Assembly,
                typeof(Reminders.Application.RemindersApplicationAssemblyMarker).Assembly,
                typeof(Scheduling.Application.SchedulingApplicationAssemblyMarker).Assembly,
                typeof(Media.Application.MediaApplicationAssemblyMarker).Assembly,
                typeof(Production.Application.ProductionApplicationAssemblyMarker).Assembly,
                typeof(Purchasing.Application.PurchasingApplicationAssemblyMarker).Assembly,
                typeof(Content.Application.ContentApplicationAssemblyMarker).Assembly,
                typeof(Warehouse.Application.WarehouseApplicationAssemblyMarker).Assembly,
                typeof(Accounting.Application.AccountingApplicationAssemblyMarker).Assembly,
                typeof(Ai.Application.AiApplicationAssemblyMarker).Assembly,
                typeof(ActivityLog.Application.ActivityLogApplicationAssemblyMarker).Assembly,
                typeof(BuildingBlocks.Application.ApplicationAssemblyMarker).Assembly
            ];
        });

    public static IServiceCollection AddSeedHostServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddIdentityInfrastructure(configuration);

        services.AddReferenceInfrastructure(configuration);
        services.AddAccountingInfrastructure(configuration);
        services.AddCatalogInfrastructure(configuration);
        services.AddCrmInfrastructure(configuration);
        // Counterparties after Crm and Reference: its first migration copies their clients and suppliers (CP-001).
        services.AddCounterpartiesInfrastructure(configuration);
        // «Угоди» (DEAL-001): only its migrations run here; the KeepinCRM import runs from the admin.
        services.AddDealsInfrastructure(configuration);
        // «Дзвінки» (TEL-001): migrations, and the task «Дзвінки Binotel» of the background tasks job.
        services.AddTelephonyInfrastructure(configuration);
        // «Листування» (MAIL-001): migrations, and the task «Листування Gmail» of the background tasks job.
        services.AddCorrespondenceInfrastructure(configuration);
        services.AddShippingInfrastructure(configuration);
        services.AddManagerPayrollInfrastructure(configuration);
        services.AddRemindersInfrastructure(configuration);
        services.AddSchedulingInfrastructure(configuration);
        services.AddMediaInfrastructure(configuration);
        // Warehouse before Production: its first migration takes over «Склад тканин» from the production schema.
        services.AddWarehouseInfrastructure(configuration);
        services.AddProductionInfrastructure(configuration);
        services.AddPurchasingInfrastructure(configuration);
        services.AddContentInfrastructure(configuration);
        services.AddAiInfrastructure(configuration);
        services.AddActivityLogInfrastructure(configuration);
        services.AddDbContext<CatalogImportDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Default"),
                x => x.MigrationsHistoryTable("__EFMigrationsHistory", CatalogImportDbContext.Schema)));
        services.AddScoped<IDatabaseMigrator, DbMigrator<CatalogImportDbContext>>();

        services.AddPricingActivationServices();
        services.AddSeedMediator();
        return services;
    }
}
