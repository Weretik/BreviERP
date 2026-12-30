using Crm.Domain.Leads;
using Crm.Domain.Leads.Conversion;

namespace Crm.Application.Abstractions.Customers.Leads;

/// <summary>What a client card is looked for by.</summary>
public sealed record LeadClientSearch(long LeadId, long? KeepinClientId, string Company, string? TaxCode, LeadContacts Contacts)
{
    public static LeadClientSearch Of(Lead lead, string? taxCode) => new(lead.Id.Value, lead.KeepinCrmClientId, lead.Company,
        string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim(), LeadContacts.Of(lead));
}

/// <summary>What the client card takes from the lead.</summary>
/// <param name="ResponsibleUserId">The lead's manager; a card that has a responsible keeps its own.</param>
public sealed record LeadClientCard(LeadClientSearch Lead, string? ContactName, int ResponsibleUserId, int ActorUserId,
    Guid RequestId);
