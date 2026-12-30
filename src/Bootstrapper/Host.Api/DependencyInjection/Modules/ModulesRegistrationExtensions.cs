using Accounting.Api.DependencyInjection;
using ActivityLog.Api.DependencyInjection;
using BuildingBlocks.Api.Authorization;
using Ai.Api.DependencyInjection;
using Catalog.Api.DependencyInjection;
using Content.Api.DependencyInjection;
using Correspondence.Api.DependencyInjection;
using Counterparties.Api.DependencyInjection;
using Crm.Api.DependencyInjection;
using Deals.Api.DependencyInjection;
using Identity.Api.DependencyInjection;
using Media.Api.DependencyInjection;
using Production.Api.DependencyInjection;
using Purchasing.Api.DependencyInjection;
using Reference.Api.DependencyInjection;
using Reminders.Api.DependencyInjection;
using Scheduling.Api.DependencyInjection;
using Telephony.Api.DependencyInjection;
using Shipping.Api.DependencyInjection;
using ManagerPayroll.Api.DependencyInjection;
using Warehouse.Api.DependencyInjection;


namespace Host.Api.DependencyInjection.Modules;

public static class ModuleRegistrationsExtensions
{
    /// <summary>Shared building blocks, then one call per module; a module registers its own layers and adapters.</summary>
    public static IServiceCollection AddModuleRegistrations(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // The signed-in user for «Журнал дій» (ACT-001); before the modules, which fall back to «nobody».
        services.AddHttpCurrentActor();
        services.AddActivityLogModule(configuration);
        services.AddIdentityModule(configuration);
        services.AddReferenceModule(configuration);
        services.AddAccountingModule(configuration);
        services.AddCatalogModule(configuration);
        services.AddCrmModule(configuration);
        // Counterparties after Crm and Reference: its first migration copies their clients and suppliers (CP-001).
        services.AddCounterpartiesModule(configuration);
        services.AddDealsModule(configuration);
        services.AddTelephonyModule(configuration);
        services.AddCorrespondenceModule(configuration);
        services.AddShippingModule(configuration);
        services.AddManagerPayrollModule(configuration);
        services.AddRemindersModule(configuration);
        services.AddSchedulingModule(configuration);
        services.AddMediaModule(configuration);
        services.AddPurchasingModule(configuration);
        services.AddContentModule(configuration);
        services.AddAiModule(configuration);
        // Warehouse before Production: its first migration takes over «Склад тканин» from the production schema.
        services.AddWarehouseModule(configuration);
        services.AddProductionModule(configuration);

        return services;
    }

    /// <summary>One call per module that has moved from controllers to Minimal API endpoints.</summary>
    public static IEndpointRouteBuilder MapModuleEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapActivityLogEndpoints();
        app.MapAiEndpoints();
        app.MapPurchasingEndpoints();
        app.MapWarehouseEndpoints();
        app.MapRemindersEndpoints();
        app.MapSchedulingEndpoints();
        app.MapMediaEndpoints();
        app.MapIdentityEndpoints();
        app.MapReferenceEndpoints();
        app.MapProductionEndpoints();
        app.MapAccountingEndpoints();
        app.MapCrmEndpoints();
        app.MapCounterpartiesEndpoints();
        app.MapDealsEndpoints();
        app.MapTelephonyEndpoints();
        app.MapCorrespondenceEndpoints();
        app.MapShippingEndpoints();
        app.MapManagerPayrollEndpoints();
        app.MapCatalogEndpoints();
        app.MapContentEndpoints();

        return app;
    }
}
