using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

namespace Identity.Application.Abstractions.AccessTokens;

/// <summary>Reads of access tokens as projections, never the aggregate (CQRS; CLI-001 SC-08).</summary>
public interface IAccessTokenReadRepository
{
    /// <summary>The tokens of <paramref name="owner"/>, newest first, without hashes.</summary>
    Task<IReadOnlyList<AccessTokenListItem>> ListAsync(UserId owner, CancellationToken cancellationToken);
}
