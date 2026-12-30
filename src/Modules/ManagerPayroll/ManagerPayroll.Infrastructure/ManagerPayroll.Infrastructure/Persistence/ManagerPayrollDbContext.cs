using BuildingBlocks.Application.Outbox;
using BuildingBlocks.Infrastructure.Database;
using BuildingBlocks.Infrastructure.Outbox;
using ManagerPayroll.Application.Abstractions;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months;
using ManagerPayroll.Domain.Rates;
using Microsoft.EntityFrameworkCore;

namespace ManagerPayroll.Infrastructure.Persistence;

/// <summary>The <c>manager_payroll</c> schema: salary months with payouts, rates and the outbox (MPAY-001 «Data»).</summary>
public sealed class ManagerPayrollDbContext(DbContextOptions<ManagerPayrollDbContext> options)
    : DbContext(options), IManagerPayrollDbContext
{
    public const string Schema = "manager_payroll";

    public DbSet<PayrollMonth> Months => Set<PayrollMonth>();
    public DbSet<PayrollRate> Rates => Set<PayrollRate>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.AddTypedIds(typeof(PayrollMonth).Assembly);
        configurationBuilder.Properties<PayrollPeriod>().HaveConversion<PayrollPeriodConverter>();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        builder.AddOutbox();
        builder.ApplyConfigurationsFromAssembly(typeof(ManagerPayrollDbContext).Assembly);
    }
}
