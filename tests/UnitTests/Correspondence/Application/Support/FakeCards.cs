using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Application.Abstractions.Cards;

namespace UnitTests.Correspondence.Application.Support;

internal sealed record TestClient(long Id, Guid PublicId, string Name, string[] Emails, int? OwnerId = null,
    bool Active = true, string? KeepinId = null);

/// <summary>Clients of «Контрагенти» in memory, with the client card's own access rule.</summary>
internal sealed class FakeCustomerCards : ICustomerCards
{
    public List<TestClient> Clients { get; } = [];

    public TestClient Add(string name, params string[] emails) => Add(new TestClient(Clients.Count + 1, Guid.NewGuid(), name, emails));

    public TestClient Add(TestClient client)
    {
        Clients.Add(client);
        return client;
    }

    public Task<CustomerCard?> FindAsync(Guid publicId, CardReader reader, CancellationToken cancellationToken) =>
        Task.FromResult(Clients.FirstOrDefault(x => x.PublicId == publicId && (reader.IsAdmin || x.OwnerId is null
            || x.OwnerId == reader.UserId)) is { } client
            ? new CustomerCard([new CustomerId(client.Id)], [client.PublicId],
                client.KeepinId is null ? [] : [client.KeepinId], client.Emails)
            : null);

    public Task<AttachableCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(Clients.FirstOrDefault(x => x.PublicId == publicId && x.Active) is { } client
            ? new AttachableCustomer(new CustomerId(client.Id), client.Name)
            : null);

    public Task<IReadOnlyList<CustomerByEmail>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CustomerByEmail>>(Clients.SelectMany(x => x.Emails.Where(emails.Contains)
            .Select(email => new CustomerByEmail(email, Name(x)))).ToArray());

    public Task<IReadOnlyDictionary<Guid, CustomerName>> FindCurrentAsync(IReadOnlyCollection<Guid> publicIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Guid, CustomerName>>(Clients.Where(x => publicIds.Contains(x.PublicId))
            .ToDictionary(x => x.PublicId, Name));

    public Task<IReadOnlyDictionary<string, CustomerName>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, CustomerName>>(Clients
            .Where(x => x.KeepinId is not null && keepinIds.Contains(x.KeepinId)).ToDictionary(x => x.KeepinId!, Name));

    private static CustomerName Name(TestClient x) => new(x.PublicId, x.Name, x.Active);
}

/// <summary>Leads of «Ліди» in memory.</summary>
internal sealed class FakeLeadCards : ILeadCards
{
    public List<LeadCard> Leads { get; } = [];

    public LeadCard Add(string name, params string[] emails)
    {
        var lead = new LeadCard(new LeadId(Leads.Count + 1), name, true, null, null, emails);
        Leads.Add(lead);
        return lead;
    }

    public void Replace(LeadCard lead) => Leads[Leads.FindIndex(x => x.Id == lead.Id)] = lead;

    public Task<LeadCard?> FindAsync(LeadId id, CancellationToken cancellationToken) =>
        Task.FromResult(Leads.FirstOrDefault(x => x.Id == id));

    public Task<IReadOnlyList<LeadCard>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeadCard>>(Leads.Where(x => x.Emails.Any(emails.Contains)).ToArray());

    public Task<IReadOnlyList<LeadCard>> FindOfCustomerAsync(CustomerCard customer, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LeadCard>>(Leads.Where(x =>
            (x.CustomerPublicId is { } id && customer.PublicIds.Contains(id))
            || (x.KeepinId is not null && customer.KeepinIds.Contains(x.KeepinId))).ToArray());
}
