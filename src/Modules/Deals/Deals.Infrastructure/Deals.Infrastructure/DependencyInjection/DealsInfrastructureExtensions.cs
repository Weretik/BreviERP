using Accounting.Contracts.Receivables;
using BuildingBlocks.Infrastructure.Database;
using Deals.Application.Abstractions;
using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Abstractions.Identity;
using Deals.Infrastructure.Adapters.Accounting;
using Deals.Infrastructure.Adapters.Counterparties;
using Deals.Infrastructure.Adapters.Identity;
using Deals.Infrastructure.Persistence;
using Deals.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Deals.Contracts.Sales;
using Deals.Infrastructure.Contracts.Sales;

namespace Deals.Infrastructure.DependencyInjection;

public static class DealsInfrastructureExtensions
{
    /// <summary>DbContext, migrator, the deal repository and the temporary KeepinCRM import.</summary>
    public static IServiceCollection AddDealsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDbContext<DealsDbContext>(options => options.UseNpgsql(connection,
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", DealsDbContext.Schema)));
        services.AddScoped<IDealsDbContext>(sp => sp.GetRequiredService<DealsDbContext>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<DealsDbContext>>();
        services.AddScoped<IDealRepository, DealRepository>();
        services.AddScoped<IDealCustomerLookup, DealCustomerLookup>();
        services.AddScoped<IDealStaffLookup, DealStaffLookup>();
        services.AddScoped<ICustomerDealTotals, CustomerDealTotalsReader>(); // port of Accounting (ADR-0019)
        services.AddScoped<IDealSalesReader, DealSalesReader>(); // contract for the managers' salary
        services.TryAddSingleton(TimeProvider.System);

        services.AddDealsKeepinCrmImport(configuration);
        return services;
    }
}
