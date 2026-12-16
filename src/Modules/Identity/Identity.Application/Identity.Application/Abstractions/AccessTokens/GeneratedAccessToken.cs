using Identity.Domain.AccessTokens;

namespace Identity.Application.Abstractions.AccessTokens;

/// <summary>
/// A token just made: the plain <paramref name="Token"/> (<c>brv_…</c>) is shown to the person once and then dropped;
/// only <paramref name="Hash"/> and <paramref name="Prefix"/> are kept.
/// </summary>
public sealed record GeneratedAccessToken(string Token, AccessTokenHash Hash, AccessTokenPrefix Prefix);
