using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Crm.Application.Abstractions.Customers.Leads;
using Crm.Domain.Leads.Conversion;

namespace IntegrationTests.Crm.LeadConversion;

/// <summary>«Контрагенти» as the conversion of a lead sees them: cards in memory, one card per lead.</summary>
public sealed class FakeLeadClients : ILeadClients
{
    private readonly Lock _gate = new();
    private readonly Dictionary<long, LeadCustomer> _byLead = [];
    private long _nextId = 100;

    /// <summary>What the search answers for every lead.</summary>
    public List<LeadClientMatch> Matches { get; } = [];

    public List<LeadClientCard> Accepted { get; } = [];

    /// <summary>New cards made.</summary>
    public int Created { get; private set; }

    public Task<IReadOnlyList<LeadClientMatch>> FindMatchesAsync(LeadClientSearch search, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeadClientMatch>>(Matches.ToArray());

    public Task<Result<LeadCustomer>> AcceptAsync(Guid? customerPublicId, LeadClientCard card, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            Accepted.Add(card);
            if (_byLead.TryGetValue(card.Lead.LeadId, out var holder)) return Task.FromResult(Result.Success(holder));
            if (customerPublicId is null) Created++;
            var customer = new LeadCustomer(new CustomerId(_nextId++), customerPublicId ?? Guid.NewGuid(), card.Lead.Company);
            _byLead[card.Lead.LeadId] = customer;
            return Task.FromResult(Result.Success(customer));
        }
    }

    /// <summary>The card was merged into another: the lead moves to it.</summary>
    public void Merge(long leadId, LeadCustomer survivor) => _byLead[leadId] = survivor;

    public Task<LeadCustomer?> FindCurrentAsync(long leadId, CancellationToken cancellationToken) =>
        Task.FromResult(_byLead.TryGetValue(leadId, out var holder) ? holder : (LeadCustomer?)null);
}
