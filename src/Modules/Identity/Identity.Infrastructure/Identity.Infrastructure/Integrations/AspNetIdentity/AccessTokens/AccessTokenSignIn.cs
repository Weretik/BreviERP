using BuildingBlocks.Domain.Identifiers.People;
using Identity.Domain.AccessTokens;
using Identity.Infrastructure.Persistence;

namespace Identity.Infrastructure.Integrations.AspNetIdentity.AccessTokens;

/// <summary>The database side of a token sign-in: find a working token by its hash and note its use (CLI-001 D6, D8).</summary>
internal sealed class AccessTokenSignIn(AppIdentityDbContext db)
{
    private static readonly TimeSpan UsedEvery = TimeSpan.FromHours(1);

    /// <summary>The owner and id of the working token with this hash, or null.</summary>
    public async Task<(AccessTokenId Id, UserId Owner)?> FindActiveAsync(AccessTokenHash hash, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var found = await db.AccessTokens.AsNoTracking()
            .Where(x => x.Hash == hash && x.RevokedAt == null && x.ExpiresAt > now)
            .Select(x => new { x.Id, x.Owner })
            .SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : (found.Id, found.Owner);
    }

    /// <summary>
    /// Writes «last used» at most once an hour (D8): one conditional UPDATE, so a busy CLI does not write on every call
    /// and two calls at once cannot conflict.
    /// </summary>
    public Task MarkUsedAsync(AccessTokenId id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var before = now - UsedEvery;
        return db.AccessTokens
            .Where(x => x.Id == id && (x.LastUsedAt == null || x.LastUsedAt < before))
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.LastUsedAt, now), cancellationToken);
    }
}
