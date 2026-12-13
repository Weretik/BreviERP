using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Telephony.Infrastructure.Persistence;

public sealed class TelephonyDbContextFactory : IDesignTimeDbContextFactory<TelephonyDbContext>
{
    public TelephonyDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<TelephonyDbContext>()
        .UseNpgsql("Host=localhost;Database=telephony_design_only;Username=design",
            x => x.MigrationsHistoryTable("__EFMigrationsHistory", TelephonyDbContext.Schema)).Options);
}
