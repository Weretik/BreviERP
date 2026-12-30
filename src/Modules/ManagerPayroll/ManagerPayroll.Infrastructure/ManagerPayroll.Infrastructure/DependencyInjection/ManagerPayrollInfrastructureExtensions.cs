using ActivityLog.Contracts.Activity;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.DomainEvents;
using BuildingBlocks.Infrastructure.Outbox;
using ManagerPayroll.Application.Abstractions;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Activity.EventHandlers;
using ManagerPayroll.Application.Features.Payouts.Shared;
using ManagerPayroll.Infrastructure.Adapters;
using ManagerPayroll.Infrastructure.Persistence;
using ManagerPayroll.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ManagerPayroll.Infrastructure.DependencyInjection;

public static class ManagerPayrollInfrastructureExtensions
{
    /// <summary>
    /// DbContext of schema <c>manager_payroll</c> with domain events and outbox, migrator, the month repository, the
    /// «Журнал дій» describers and the adapters to Deals, Identity and Accounting.
    /// </summary>
    public static IServiceCollection AddManagerPayrollInfrastructure(this IServiceCollection services,
        IConfiguration configuration)
    {
        var connection = configuration.GetConnectionString("Default")
                         ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");
        services.AddDomainEvents();
        services.AddScoped<IActivityDescriber, SalaryPayoutActivity>();
        services.AddScoped<IActivityDescriber, PayrollSettingsActivity>();
        services.AddDbContext<ManagerPayrollDbContext>((provider, options) => options
            .UseNpgsql(connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", ManagerPayrollDbContext.Schema))
            .AddDomainEvents(provider));
        services.AddScoped<IManagerPayrollDbContext>(sp => sp.GetRequiredService<ManagerPayrollDbContext>());
        services.AddScoped<IDatabaseMigrator, DbMigrator<ManagerPayrollDbContext>>();
        services.AddScoped<IPayrollMonthRepository, PayrollMonthRepository>();
        services.AddOutbox<ManagerPayrollDbContext>();
        services.AddOutboxHandler<SyncPayoutExpenseOutboxHandler>();
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<IPayrollDealReader, PayrollDealReader>();
        services.AddScoped<IPayrollStaffReader, PayrollStaffReader>();
        services.AddScoped<IPayrollExpenseBook, PayrollExpenseBook>();
        return services;
    }
}
