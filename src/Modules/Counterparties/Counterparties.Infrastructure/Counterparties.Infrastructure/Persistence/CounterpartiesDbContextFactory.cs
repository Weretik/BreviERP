using Microsoft.EntityFrameworkCore.Design;

namespace Counterparties.Infrastructure.Persistence;

public sealed class CounterpartiesDbContextFactory : IDesignTimeDbContextFactory<CounterpartiesDbContext>
{
    public CounterpartiesDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<CounterpartiesDbContext>()
        .UseNpgsql("Host=localhost;Database=counterparties_design_only;Username=design",
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", CounterpartiesDbContext.Schema)).Options);
}
