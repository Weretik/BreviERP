using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Deals.Infrastructure.Persistence;

public sealed class DealsDbContextFactory : IDesignTimeDbContextFactory<DealsDbContext>
{
    public DealsDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<DealsDbContext>()
        .UseNpgsql("Host=localhost;Database=deals_design_only;Username=design",
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", DealsDbContext.Schema)).Options);
}
