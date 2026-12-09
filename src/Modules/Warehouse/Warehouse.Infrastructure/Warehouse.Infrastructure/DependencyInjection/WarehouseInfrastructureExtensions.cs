using ActivityLog.Contracts.Activity;
using Counterparties.Contracts.Suppliers;
using BuildingBlocks.Infrastructure.DomainEvents;
using Warehouse.Application.Features.Activity.EventHandlers;
using Warehouse.Infrastructure.Adapters.Identity;
using Warehouse.Infrastructure.Adapters.Production;
using Warehouse.Infrastructure.Adapters.Reference;
using Production.Contracts.FabricPlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Warehouse.Application.Abstractions;
using Warehouse.Infrastructure.Persistence;
using Warehouse.Application.Features.Stock.Shared;
using Warehouse.Application.Features.Stock.Shared.Facts;
using Warehouse.Application.Features.Stock.Shared.Booking;
using Warehouse.Application.Features.Stock.Shared.Operations;
using Warehouse.Application.Features.Stock.Shared.Plans;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.Outbox;

namespace Warehouse.Infrastructure.DependencyInjection;

public static class WarehouseInfrastructureExtensions
{
    /// <summary>
    /// DbContext of schema <c>warehouse</c>, its migrator and the stock services. Register it before Production: its
    /// first migration copies «Склад тканин» from the production schema, which Production then drops.
    /// </summary>
    public static IServiceCollection AddWarehouseInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDomainEvents();
        services.AddScoped<IActivityDescriber, FabricMovementActivity>();
        services.AddScoped<IActivityDescriber, FabricRevisionActivity>();
        services.AddDbContext<WarehouseDbContext>((provider, options) => options
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", WarehouseDbContext.Schema))
            .AddDomainEvents(provider));
        services.AddScoped<IWarehouseDbContext>(sp => sp.GetRequiredService<WarehouseDbContext>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<WarehouseDbContext>>();
        services.AddScoped<StockReservations>();
        services.AddScoped<FabricBookingCalculator>();
        services.AddScoped<StockOperations>();
        services.AddScoped<StockPairs>();
        services.AddScoped<MovementRevisions>();
        services.AddScoped<StockChanges>();
        services.AddScoped<WarehouseColors>();
        services.AddScoped<ItemFabricCards>();
        services.AddScoped<ItemPlans>();
        services.AddScoped<StockFacts>();
        services.AddScoped<FabricHistory>();
        services.AddOutbox<WarehouseDbContext>();
        services.AddOutboxHandler<RecordFabricHistoryOutboxHandler>();

        // Ports that Production declares in its Contracts and Warehouse implements (ADR-0019).
        services.AddScoped<IStockFacts>(sp => sp.GetRequiredService<StockFacts>());
        services.TryAddSingleton(TimeProvider.System);

        // Adapters from other modules' Contracts to this module's ports.
        services.AddScoped<IWarehouseReferenceReader, WarehouseReferenceReader>();
        services.AddScoped<IWarehouseStaffReader, WarehouseStaffReader>();
        services.AddScoped<IWarehouseProductionReader, WarehouseProductionReader>();

        // The port Counterparties declares and Warehouse implements (ADR-0019).
        services.AddScoped<ISupplierUsageSource, WarehouseSupplierUsage>();
        return services;
    }
}
