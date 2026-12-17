namespace Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

/// <summary>One row of the token list: never the token or its hash, only what the person needs to recognise it.</summary>
public sealed record AccessTokenListItem(
    Guid Id,
    string Name,
    string Prefix,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset? RevokedAt);
