

namespace Identity.Infrastructure.Persistence.Configurations.Users;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("AspNetUsers");
        builder.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.AvatarPath).HasMaxLength(200);
        builder.Property(x => x.CliAccessAllowed).HasColumnName("cli_access_allowed").HasDefaultValue(false);
        builder
            .HasMany(x => x.UserRoles)
            .WithOne(x => x.User)
            .HasForeignKey(x => x.UserId);

    }
}
