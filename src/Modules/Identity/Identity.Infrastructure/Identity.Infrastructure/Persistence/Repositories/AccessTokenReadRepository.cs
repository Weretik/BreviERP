using Identity.Application.Abstractions.AccessTokens;
using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;
using BuildingBlocks.Domain.Identifiers.People;

namespace Identity.Infrastructure.Persistence.Repositories;

/// <summary>The token list as a projection (CQRS): no tracking, no hash.</summary>
internal sealed class AccessTokenReadRepository(AppIdentityDbContext db) : IAccessTokenReadRepository
{
    public async Task<IReadOnlyList<AccessTokenListItem>> ListAsync(UserId owner, CancellationToken cancellationToken) =>
        await db.AccessTokens.AsNoTracking()
            .Where(x => x.Owner == owner)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AccessTokenListItem(x.Id.Value, x.Name, x.Prefix.Value, x.CreatedAt, x.ExpiresAt,
                x.LastUsedAt, x.RevokedAt))
            .ToListAsync(cancellationToken);
}
