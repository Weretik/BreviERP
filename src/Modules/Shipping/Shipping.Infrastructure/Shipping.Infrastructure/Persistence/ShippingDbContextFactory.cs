using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Shipping.Infrastructure.Persistence;

public sealed class ShippingDbContextFactory : IDesignTimeDbContextFactory<ShippingDbContext>
{
    public ShippingDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ShippingDbContext>()
        .UseNpgsql("Host=localhost;Database=shipping_design_only;Username=design",
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", ShippingDbContext.Schema)).Options);
}
