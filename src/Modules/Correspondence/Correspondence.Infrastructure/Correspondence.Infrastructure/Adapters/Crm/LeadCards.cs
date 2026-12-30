using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Application.Abstractions.Cards;
using Crm.Contracts.Leads;

namespace Correspondence.Infrastructure.Adapters.Crm;

/// <summary>Leads of «Ліди» through Crm.Contracts (MAIL-001 R-04).</summary>
internal sealed class LeadCards(ILeadEmailDirectory leads) : ILeadCards
{
    public async Task<LeadCard?> FindAsync(LeadId id, CancellationToken cancellationToken) =>
        await leads.FindCardAsync(id.Value, cancellationToken) is { } lead ? Card(lead) : null;

    public async Task<IReadOnlyList<LeadCard>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken) =>
        (await leads.FindByEmailsAsync(emails, cancellationToken)).Select(Card).ToArray();

    public async Task<IReadOnlyList<LeadCard>> FindOfCustomerAsync(CustomerCard customer,
        CancellationToken cancellationToken) =>
        (await leads.FindOfCustomerAsync(customer.PublicIds, customer.KeepinIds, cancellationToken)).Select(Card).ToArray();

    private static LeadCard Card(LeadEmailCard x) =>
        new(new LeadId(x.Id), x.Company, x.Open, x.CustomerPublicId, x.KeepinId, x.Emails);
}
