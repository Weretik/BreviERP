namespace Crm.Domain.Leads.Events;

/// <summary>A manager added a lead in the admin (R-15, ACT-001).</summary>
public sealed record LeadCreated(Lead Lead) : IDomainEvent;

/// <summary>A manager took a free lead (ACT-001).</summary>
public sealed record LeadTaken(Lead Lead) : IDomainEvent;

/// <summary>Admin gave the lead to <paramref name="Owner"/> (R-14, ACT-001); <paramref name="FormerOwner"/> is null for a free lead.</summary>
public sealed record LeadOwnerAssigned(Lead Lead, string Owner, string? FormerOwner) : IDomainEvent;

/// <summary>A lead went back to «Вільні» (ACT-001).</summary>
public sealed record LeadReleased(Lead Lead, string FormerOwner) : IDomainEvent;

/// <summary>A lead became the client <paramref name="Customer"/> (LEAD-003, ACT-001).</summary>
public sealed record LeadConverted(Lead Lead, string Customer) : IDomainEvent;

/// <summary>A manager recorded a call (ACT-001).</summary>
public sealed record LeadCallRecorded(Lead Lead, string ResultName, string? Comment, DateTimeOffset? NextContactAt)
    : IDomainEvent;
