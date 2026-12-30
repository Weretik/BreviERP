using Crm.Application.Abstractions.Customers.Leads;

namespace Crm.Application.Features.Leads.Shared.Converting;

internal static class LeadClientLinks
{
    /// <summary>Points the lead at the card that has it now: the card may have been merged or renamed since (R-09).</summary>
    public static async Task<LeadDetailResponse> WithCurrentClientAsync(this ILeadClients clients, LeadDetailResponse lead,
        CancellationToken cancellationToken) =>
        lead.Client is { } link && await clients.FindCurrentAsync(lead.Id, cancellationToken) is { } current
            ? lead with { Client = link with { CustomerPublicId = current.PublicId, Name = current.Name } }
            : lead;
}
