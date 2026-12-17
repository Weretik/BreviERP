using Identity.Application.Features.AccessTokens.Queries.GetMyAccessTokens;

namespace Identity.Api.Endpoints.AccessTokens.Shared;

/// <summary>A token in a list: never the token itself or its hash, only the first characters to recognise it.</summary>
public sealed record AccessTokenResponse(
    Guid Id,
    string Name,
    string Prefix,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset? RevokedAt)
{
    public static AccessTokenResponse From(AccessTokenListItem item) =>
        new(item.Id, item.Name, item.Prefix, item.CreatedAt, item.ExpiresAt, item.LastUsedAt, item.RevokedAt);
}
