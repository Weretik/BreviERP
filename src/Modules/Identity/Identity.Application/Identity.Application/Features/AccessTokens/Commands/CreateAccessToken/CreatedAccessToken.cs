namespace Identity.Application.Features.AccessTokens.Commands.CreateAccessToken;

/// <summary>The new token; <paramref name="Token"/> is the only time the plain value ever leaves the server.</summary>
public sealed record CreatedAccessToken(Guid Id, string Name, string Token, string Prefix, DateTimeOffset ExpiresAt);
