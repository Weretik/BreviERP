using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Correspondence.Infrastructure.Persistence;

public sealed class CorrespondenceDbContextFactory : IDesignTimeDbContextFactory<CorrespondenceDbContext>
{
    public CorrespondenceDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<CorrespondenceDbContext>()
            .UseNpgsql("Host=localhost;Database=correspondence_design_only;Username=design",
                x => x.MigrationsHistoryTable("__EFMigrationsHistory", CorrespondenceDbContext.Schema)).Options);
}
