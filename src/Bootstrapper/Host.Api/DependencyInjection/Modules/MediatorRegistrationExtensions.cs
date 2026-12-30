using Accounting.Application;
using ActivityLog.Application;
using BuildingBlocks.Application;
using Catalog.Application;
using Crm.Application;
using Correspondence.Application;
using Counterparties.Application;
using Deals.Application;
using Telephony.Application;
using Shipping.Application;
using ManagerPayroll.Application;
using BuildingBlocks.Application.Behaviors;
using Identity.Application;
using Reference.Application;
using Reminders.Application;
using Scheduling.Application;
using Media.Application;
using Production.Application;
using Purchasing.Application;
using Content.Application;
using Warehouse.Application;
using Ai.Application;


namespace Host.Api.DependencyInjection.Modules;

public static class MediatorRegistrationExtensions
{
    public static IServiceCollection AddMediatorPipeline(this IServiceCollection services)
    {
        // OutboxAfterCommandBehavior needs the saved-ids list and the dispatcher, even in a host with few modules.
        services.AddDomainEvents();
        services.AddMediator(options =>
        {
            options.ServiceLifetime = ServiceLifetime.Scoped;

            options.Assemblies =
            [
                typeof(IdentityApplicationAssemblyMarker).Assembly,
                typeof(CatalogApplicationAssemblyMarker).Assembly,
                typeof(CrmApplicationAssemblyMarker).Assembly,
                typeof(CounterpartiesApplicationAssemblyMarker).Assembly,
                typeof(DealsApplicationAssemblyMarker).Assembly,
                typeof(TelephonyApplicationAssemblyMarker).Assembly,
                typeof(CorrespondenceApplicationAssemblyMarker).Assembly,
                typeof(ShippingApplicationAssemblyMarker).Assembly,
                typeof(ManagerPayrollApplicationAssemblyMarker).Assembly,
                typeof(ReferenceApplicationAssemblyMarker).Assembly,
                typeof(RemindersApplicationAssemblyMarker).Assembly,
                typeof(SchedulingApplicationAssemblyMarker).Assembly,
                typeof(MediaApplicationAssemblyMarker).Assembly,
                typeof(ProductionApplicationAssemblyMarker).Assembly,
                typeof(PurchasingApplicationAssemblyMarker).Assembly,
                typeof(ContentApplicationAssemblyMarker).Assembly,
                typeof(WarehouseApplicationAssemblyMarker).Assembly,
                typeof(AccountingApplicationAssemblyMarker).Assembly,
                typeof(AiApplicationAssemblyMarker).Assembly,
                typeof(ActivityLogApplicationAssemblyMarker).Assembly,
                typeof(ApplicationAssemblyMarker).Assembly
            ];

            options.PipelineBehaviors =
            [
                typeof(RequestLoggingBehavior<,>),
                typeof(OutboxAfterCommandBehavior<,>),
                typeof(ReadCacheInvalidationBehavior<,>),
                typeof(PerformanceBehavior<,>),
                typeof(ValidationBehavior<,>),
                typeof(ExceptionBehavior<,>)
            ];
        });

        return services;
    }
}
