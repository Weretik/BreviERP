using BuildingBlocks.Domain.Events;

namespace Identity.Domain.AccessTokens.Events;

/// <summary>A token was made or revoked (CLI-001 D9). It carries the token, never its value.</summary>
public sealed record AccessTokenRecorded(AccessToken Token, AccessTokenAction Action) : IDomainEvent;
