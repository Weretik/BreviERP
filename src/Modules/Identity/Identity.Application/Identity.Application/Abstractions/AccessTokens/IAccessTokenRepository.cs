using Identity.Domain.AccessTokens;

namespace Identity.Application.Abstractions.AccessTokens;

/// <summary>Access tokens for commands (CLI-001); never saves on its own, the handler saves once.</summary>
public interface IAccessTokenRepository
{
    /// <summary>How many tokens of <paramref name="owner"/> still work at <paramref name="now"/> (D5).</summary>
    Task<int> CountActiveAsync(UserId owner, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>One token, tracked for a change; null when there is none.</summary>
    Task<AccessToken?> GetAsync(AccessTokenId id, CancellationToken cancellationToken);

    void Add(AccessToken token);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
