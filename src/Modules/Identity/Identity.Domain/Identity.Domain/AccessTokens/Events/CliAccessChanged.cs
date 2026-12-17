using BuildingBlocks.Domain.Events;

namespace Identity.Domain.AccessTokens.Events;

/// <summary>The director turned «Доступ через CLI» on or off for a staff member (CLI-001 D3, D9).</summary>
public sealed record CliAccessChanged(UserId User, string FullName, bool Allowed) : IDomainEvent;
