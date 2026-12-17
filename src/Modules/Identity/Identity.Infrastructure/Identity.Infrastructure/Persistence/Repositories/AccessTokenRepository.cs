using Identity.Application.Abstractions.AccessTokens;
using Identity.Domain.AccessTokens;
using BuildingBlocks.Domain.Identifiers.People;

namespace Identity.Infrastructure.Persistence.Repositories;

/// <summary>Access tokens for commands (CLI-001); the handler saves once.</summary>
internal sealed class AccessTokenRepository(AppIdentityDbContext db) : IAccessTokenRepository
{
    public Task<int> CountActiveAsync(UserId owner, DateTimeOffset now, CancellationToken cancellationToken) =>
        db.AccessTokens.CountAsync(x => x.Owner == owner && x.RevokedAt == null && x.ExpiresAt > now, cancellationToken);

    public Task<AccessToken?> GetAsync(AccessTokenId id, CancellationToken cancellationToken) =>
        db.AccessTokens.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public void Add(AccessToken token) => db.AccessTokens.Add(token);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
