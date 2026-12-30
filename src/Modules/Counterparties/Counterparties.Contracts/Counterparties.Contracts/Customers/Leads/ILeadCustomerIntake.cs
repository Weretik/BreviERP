using Ardalis.Result;

namespace Counterparties.Contracts.Customers.Leads;

/// <summary>
/// How a lead of another module becomes a client (LEAD-003): find the cards that may already be this company, then give
/// the lead to one of them or make a new card. Every client is considered, without the manager's access rule.
/// </summary>
public interface ILeadCustomerIntake
{
    /// <summary>Not merged cards that share something with the lead, the surest match first; used or not used ones.</summary>
    Task<IReadOnlyList<LeadCustomerMatch>> FindMatchesAsync(LeadCustomerQuery query, CancellationToken cancellationToken);

    /// <summary>
    /// Gives the lead to <paramref name="customerPublicId"/>, or to a new card when it is null. One lead belongs to one
    /// card: a repeat returns that card, and another card is refused with a conflict.
    /// </summary>
    Task<Result<CustomerRef>> AcceptAsync(Guid? customerPublicId, LeadCustomerCard lead, CancellationToken cancellationToken);

    /// <summary>The card that has this lead now: the surviving one after a merge; null when no card took it.</summary>
    Task<CustomerRef?> FindHolderAsync(long leadId, CancellationToken cancellationToken);
}
