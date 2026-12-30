using BuildingBlocks.Application.Outbox;

namespace ManagerPayroll.Application.Abstractions;

/// <summary>Persistence port of «Зарплата менеджерів»; implemented by ManagerPayrollDbContext. Queries read it without tracking.</summary>
public interface IManagerPayrollDbContext
{
    DbSet<PayrollMonth> Months { get; }
    DbSet<PayrollRate> Rates { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
