using Crm.Domain.Leads.Conversion;

namespace Crm.Application.Abstractions.Customers.Leads;

/// <summary>
/// Client cards for a lead that becomes a client (LEAD-003); an adapter reaches them through Counterparties.Contracts.
/// </summary>
public interface ILeadClients
{
    /// <summary>Cards that may already be the lead's company, the surest first; nothing is chosen for the person.</summary>
    Task<IReadOnlyList<LeadClientMatch>> FindMatchesAsync(LeadClientSearch search, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the lead to the card <paramref name="customerPublicId"/>, or to a new one when it is null. A repeat for the
    /// same lead returns the card that already has it.
    /// </summary>
    Task<Result<LeadCustomer>> AcceptAsync(Guid? customerPublicId, LeadClientCard card, CancellationToken cancellationToken);

    /// <summary>The card that has the lead now: the surviving one after a merge.</summary>
    Task<LeadCustomer?> FindCurrentAsync(long leadId, CancellationToken cancellationToken);
}
