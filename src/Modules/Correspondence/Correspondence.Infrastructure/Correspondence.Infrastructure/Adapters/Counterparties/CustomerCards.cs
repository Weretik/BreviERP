using BuildingBlocks.Domain.Identifiers.People;
using Correspondence.Application.Abstractions.Cards;
using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.Emails;

namespace Correspondence.Infrastructure.Adapters.Counterparties;

/// <summary>Clients of «Контрагенти» through Counterparties.Contracts (MAIL-001 R-04).</summary>
internal sealed class CustomerCards(ICustomerEmailDirectory emails, ICustomerDirectory customers) : ICustomerCards
{
    /// <summary>The most KeepinCRM ids one lookup takes.</summary>
    private const int ChunkSize = 5000;

    public async Task<CustomerCard?> FindAsync(Guid publicId, CardReader reader, CancellationToken cancellationToken) =>
        await emails.FindCardAsync(publicId, new CustomerCardReader(reader.UserId, reader.IsAdmin), cancellationToken)
            is { } card
            ? new CustomerCard(card.InternalIds.Select(x => new CustomerId(x)).ToArray(), card.PublicIds, card.KeepinIds,
                card.Emails)
            : null;

    public async Task<AttachableCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        await customers.FindActiveAsync(publicId, cancellationToken) is { } customer
            ? new AttachableCustomer(new CustomerId(customer.Id), customer.DisplayName)
            : null;

    public async Task<IReadOnlyList<CustomerByEmail>> FindByEmailsAsync(IReadOnlyCollection<string> addresses,
        CancellationToken cancellationToken) =>
        (await emails.FindByEmailsAsync(addresses, cancellationToken))
        .Select(x => new CustomerByEmail(x.Email, new CustomerName(x.PublicId, x.Name, x.Active))).ToArray();

    public async Task<IReadOnlyDictionary<Guid, CustomerName>> FindCurrentAsync(IReadOnlyCollection<Guid> publicIds,
        CancellationToken cancellationToken) =>
        (await emails.FindCurrentCardsAsync(publicIds, cancellationToken))
        .ToDictionary(x => x.Key, x => new CustomerName(x.Value.PublicId, x.Value.Name, x.Value.Active));

    public async Task<IReadOnlyDictionary<string, CustomerName>> FindByKeepinIdsAsync(
        IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, CustomerName>(StringComparer.Ordinal);
        foreach (var chunk in keepinIds.Chunk(ChunkSize))
            foreach (var customer in await customers.FindByKeepinIdsAsync(chunk, cancellationToken))
                if (customer.KeepinId is { } keepinId)
                    found[keepinId] = new CustomerName(customer.PublicId, customer.DisplayName, customer.Active);
        return found;
    }
}
