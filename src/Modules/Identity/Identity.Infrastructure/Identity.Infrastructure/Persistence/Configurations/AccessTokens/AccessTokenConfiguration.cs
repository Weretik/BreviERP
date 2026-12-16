using Identity.Domain.AccessTokens;

namespace Identity.Infrastructure.Persistence.Configurations.AccessTokens;

/// <summary>Table <c>identity.access_tokens</c> (CLI-001 «Data»): one row per token, the hash and never the token.</summary>
public sealed class AccessTokenConfiguration : IEntityTypeConfiguration<AccessToken>
{
    public void Configure(EntityTypeBuilder<AccessToken> builder)
    {
        builder.ToTable("access_tokens");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Owner).HasColumnName("user_id").IsRequired();
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(AccessToken.NameMaxLength).IsRequired();
        builder.Property(x => x.Hash).HasColumnName("token_hash")
            .HasConversion(x => x.Value, x => AccessTokenHash.From(x).Value)
            .HasMaxLength(AccessTokenHash.Length).IsFixedLength().IsRequired();
        builder.Property(x => x.Prefix).HasColumnName("token_prefix")
            .HasConversion(x => x.Value, x => AccessTokenPrefix.From(x).Value)
            .HasMaxLength(AccessTokenPrefix.Length).IsFixedLength().IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(x => x.LastUsedAt).HasColumnName("last_used_at");
        builder.Property(x => x.RevokedAt).HasColumnName("revoked_at");

        // Sign-in finds a token by its hash: one row at most.
        builder.HasIndex(x => x.Hash).IsUnique();
        // The person's list and the count of their working tokens.
        builder.HasIndex(x => new { x.Owner, x.RevokedAt, x.ExpiresAt });

        // The foreign key to identity."AspNetUsers" (cascade on delete) is written by migration AddAccessTokens: EF cannot
        // relate the typed UserId to the int key of an ASP.NET Identity user.
    }
}
