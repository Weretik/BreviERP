using BuildingBlocks.Domain.Events;
using Identity.Domain.AccessTokens.Events;

namespace Identity.Domain.AccessTokens;

/// <summary>
/// A personal access token of the admin CLI (CLI-001, ADR-0026): who owns it, until when it works and whether it was
/// revoked. It knows only the hash of the token. Whether the owner may still use the CLI (blocked, CLI access taken
/// away) is checked at sign-in, outside this aggregate (D6).
/// </summary>
public sealed class AccessToken : DomainEventSource, IAggregateRoot
{
    public const int NameMaxLength = 60;
    public const int MaxActivePerOwner = 5;

    private AccessToken()
    {
        Name = string.Empty;
    }

    private AccessToken(AccessTokenId id, UserId owner, string name, AccessTokenHash hash, AccessTokenPrefix prefix,
        DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        Id = id;
        Owner = owner;
        Name = name;
        Hash = hash;
        Prefix = prefix;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public AccessTokenId Id { get; private set; }
    public UserId Owner { get; private set; }
    public string Name { get; private set; }
    public AccessTokenHash Hash { get; private set; }
    public AccessTokenPrefix Prefix { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>Written by a set-based update at most once an hour (D8), never through this class.</summary>
    public DateTimeOffset? LastUsedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>
    /// A new token of <paramref name="owner"/>, who already has <paramref name="activeTokens"/> working ones (D5).
    /// </summary>
    public static DomainResult<AccessToken> Create(UserId owner, string? name, AccessTokenHash hash,
        AccessTokenPrefix prefix, AccessTokenLifetime lifetime, int activeTokens, DateTimeOffset now)
    {
        var clean = name?.Trim();
        if (string.IsNullOrEmpty(clean)) return AccessTokenErrors.NameRequired;
        if (clean.Length > NameMaxLength) return AccessTokenErrors.NameTooLong;
        if (activeTokens >= MaxActivePerOwner) return AccessTokenErrors.TooMany;

        var token = new AccessToken(AccessTokenId.New(now), owner, clean, hash, prefix, now, lifetime.ExpiryFrom(now));
        token.Raise(new AccessTokenRecorded(token, AccessTokenAction.Created));
        return token;
    }

    /// <summary>Stops the token; revoking it again keeps the first time and changes nothing.</summary>
    public void Revoke(DateTimeOffset now)
    {
        if (RevokedAt is not null) return;
        RevokedAt = now;
        Raise(new AccessTokenRecorded(this, AccessTokenAction.Revoked));
    }

    /// <summary>Whether the token itself still works at <paramref name="now"/>.</summary>
    public bool IsActiveAt(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;
}
