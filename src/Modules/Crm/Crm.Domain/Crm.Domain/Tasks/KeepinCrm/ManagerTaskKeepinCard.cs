using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Tasks.ValueObjects;

namespace Crm.Domain.Tasks.KeepinCrm;

/// <summary>
/// A KeepinCRM task in Brevi's words (TSK-002): who does it and who gave it, already matched to Brevi users; the client
/// (<paramref name="CustomerPublicId"/>) or, when the KeepinCRM client is a lead, the lead. <paramref name="CompletedAt"/>
/// set means done.
/// </summary>
public sealed record ManagerTaskKeepinCard(
    KeepinCrmTaskId KeepinCrmTaskId,
    string Title,
    string? Description,
    ManagerTaskPerson Assignee,
    ManagerTaskPerson Author,
    DateTimeOffset DueAt,
    bool IsUrgent,
    DateTimeOffset? CompletedAt,
    Guid? CustomerPublicId,
    string? CustomerName,
    LeadId? LeadId);
