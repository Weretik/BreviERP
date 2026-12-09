using Crm.Domain.Leads.Identifiers;

namespace Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

/// <summary>
/// The Brevi record of a KeepinCRM client: a client of «Клієнти» (<paramref name="CustomerPublicId"/> and its name) or
/// a lead (<paramref name="LeadId"/>), never both.
/// </summary>
public sealed record KeepinCrmTaskLink(Guid? CustomerPublicId, string? CustomerName, LeadId? LeadId)
{
    public static KeepinCrmTaskLink Customer(Guid publicId, string name) => new(publicId, name, null);

    public static KeepinCrmTaskLink Lead(LeadId leadId) => new(null, null, leadId);
}
