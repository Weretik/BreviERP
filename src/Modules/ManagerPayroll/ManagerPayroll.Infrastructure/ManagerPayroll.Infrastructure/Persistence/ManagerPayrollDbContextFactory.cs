using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ManagerPayroll.Infrastructure.Persistence;

public sealed class ManagerPayrollDbContextFactory : IDesignTimeDbContextFactory<ManagerPayrollDbContext>
{
    public ManagerPayrollDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ManagerPayrollDbContext>()
        .UseNpgsql("Host=localhost;Database=manager_payroll_design_only;Username=design",
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", ManagerPayrollDbContext.Schema)).Options);
}
