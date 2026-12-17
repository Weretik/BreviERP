using BuildingBlocks.Infrastructure.Outbox;
using Identity.Domain.AccessTokens;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Identity.Infrastructure.Persistence.Configurations;
using Identity.Infrastructure.Persistence.Configurations.Users;

namespace Identity.Infrastructure.Persistence;

public class AppIdentityDbContext(DbContextOptions<AppIdentityDbContext> options)
    : IdentityDbContext<AppUser, AppRole, int, IdentityUserClaim<int>, AppUserRole, IdentityUserLogin<int>,
        IdentityRoleClaim<int>, IdentityUserToken<int>>(options), IDataProtectionKeyContext
{
    public const string Schema = "identity";

    // Data Protection keys sign the session cookie; shared by every Cloud Run instance.
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    // «Права доступу»: the saved rights of each role.
    public DbSet<RoleAccess> RoleAccess => Set<RoleAccess>();

    // Personal access tokens of the admin CLI (CLI-001): only their hashes.
    public DbSet<AccessToken> AccessTokens => Set<AccessToken>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(AccessToken).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema(Schema);
        base.OnModelCreating(builder);
        // Token and CLI-switch events go to «Журнал дій» through this outbox (CLI-001 D9, ADR-0016).
        builder.AddOutbox();
        builder.ApplyConfigurationsFromAssembly(
            typeof(AppIdentityDbContext).Assembly,
            type => type.Namespace?.StartsWith("Identity.Infrastructure.Persistence") ?? false);
    }
}
