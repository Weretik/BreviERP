using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.Leads;
using Crm.Application.Abstractions.Customers.Leads;
using Crm.Domain.Leads.Conversion;

namespace Crm.Infrastructure.Adapters.Counterparties;

/// <summary>Leads that become clients through Counterparties.Contracts (LEAD-003).</summary>
internal sealed class LeadClients(ILeadCustomerIntake customers) : ILeadClients
{
    public async Task<IReadOnlyList<LeadClientMatch>> FindMatchesAsync(LeadClientSearch search,
        CancellationToken cancellationToken)
    {
        var query = new LeadCustomerQuery(search.LeadId, search.KeepinClientId, search.Company, search.TaxCode,
            search.Contacts.Phones, search.Contacts.Emails);
        return (await customers.FindMatchesAsync(query, cancellationToken))
            .Select(x => new LeadClientMatch(x.PublicId, x.DisplayName, x.TaxCode, x.ResponsibleName, x.Active,
                x.Reasons.Select(Reason).ToArray()))
            .ToArray();
    }

    public async Task<Result<LeadCustomer>> AcceptAsync(Guid? customerPublicId, LeadClientCard card,
        CancellationToken cancellationToken)
    {
        var lead = card.Lead;
        var accepted = await customers.AcceptAsync(customerPublicId, new LeadCustomerCard(lead.LeadId, lead.KeepinClientId,
            lead.Company, lead.TaxCode, card.ContactName, lead.Contacts.Phones, lead.Contacts.Emails,
            card.ResponsibleUserId, card.ActorUserId, card.RequestId), cancellationToken);
        return accepted.Map(Customer);
    }

    public async Task<LeadCustomer?> FindCurrentAsync(long leadId, CancellationToken cancellationToken) =>
        await customers.FindHolderAsync(leadId, cancellationToken) is { } holder ? Customer(holder) : null;

    private static LeadCustomer Customer(CustomerRef customer) =>
        new(new CustomerId(customer.Id), customer.PublicId, customer.DisplayName);

    private static LeadClientReason Reason(LeadMatchReason reason) => reason switch
    {
        LeadMatchReason.Lead => LeadClientReason.Lead,
        LeadMatchReason.KeepinCrm => LeadClientReason.KeepinCrm,
        LeadMatchReason.TaxCode => LeadClientReason.TaxCode,
        LeadMatchReason.Phone => LeadClientReason.Phone,
        LeadMatchReason.Email => LeadClientReason.Email,
        _ => LeadClientReason.Name,
    };
}
