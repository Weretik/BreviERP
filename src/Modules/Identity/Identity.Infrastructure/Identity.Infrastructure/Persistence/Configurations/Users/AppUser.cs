using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Identity.Domain.AccessTokens.Events;

namespace Identity.Infrastructure.Persistence.Configurations.Users;

/// <summary>
/// A staff account. ASP.NET Identity owns it, so it cannot extend <see cref="DomainEventSource"/>; it keeps its domain
/// events the same way (a plain field behind explicit members, not mapped) so the module's save writes them to the
/// outbox (ADR-0016, CLI-001 D9).
/// </summary>
public class AppUser : IdentityUser<int>, IHasDomainEvents
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public string FullName { get; set; } = string.Empty;

    /// <summary>Avatar file key relative to the avatars folder; the URL is built at read time.</summary>
    public string? AvatarPath { get; set; }

    /// <summary>«Доступ через CLI» (CLI-001 D3): set only by the director, through <see cref="SetCliAccess"/>.</summary>
    public bool CliAccessAllowed { get; set; }
    public virtual ICollection<AppUserRole> UserRoles { get; set; } = new List<AppUserRole>();

    IReadOnlyCollection<IDomainEvent> IHasDomainEvents.DomainEvents => _domainEvents;

    void IHasDomainEvents.ClearDomainEvents() => _domainEvents.Clear();

    /// <summary>Turns «Доступ через CLI» on or off; the same value again changes nothing and is not logged.</summary>
    public void SetCliAccess(bool allowed)
    {
        if (CliAccessAllowed == allowed) return;
        CliAccessAllowed = allowed;
        _domainEvents.Add(new CliAccessChanged(new UserId(Id), FullName, allowed));
    }
}
