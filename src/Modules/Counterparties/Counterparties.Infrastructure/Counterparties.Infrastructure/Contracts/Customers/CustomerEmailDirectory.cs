using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Queries.GetCurrentCustomers;
using Counterparties.Application.Features.Customers.Queries.GetCustomerEmails;
using Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByEmails;
using Counterparties.Contracts.Customers.Emails;
using Mediator;

namespace Counterparties.Infrastructure.Contracts.Customers;

/// <summary>Clients by e-mail for «Листування» through the customer queries (MAIL-001 R-04).</summary>
internal sealed class CustomerEmailDirectory(ISender sender) : ICustomerEmailDirectory
{
    public async Task<CustomerEmailCard?> FindCardAsync(Guid publicId, CustomerCardReader reader,
        CancellationToken cancellationToken)
    {
        if (publicId == Guid.Empty) return null;
        var own = await sender.Send(new GetCustomerEmailsQuery(publicId, new CustomerActor(reader.UserId, reader.IsAdmin)),
            cancellationToken);
        if (own is null) return null;
        var keys = await sender.Send(new GetCustomerLinkKeysQuery(publicId), cancellationToken);
        return keys is null ? null : new CustomerEmailCard(keys.InternalIds, keys.PublicIds, own.KeepinIds, own.Emails);
    }

    public async Task<IReadOnlyList<CustomerEmailMatch>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken)
    {
        var found = new List<CustomerEmailMatch>();
        foreach (var chunk in emails.Distinct(StringComparer.Ordinal).Chunk(GetCustomersByEmailsQuery.MaxEmails))
            found.AddRange((await sender.Send(new GetCustomersByEmailsQuery(chunk), cancellationToken))
                .Select(x => new CustomerEmailMatch(x.Email, x.PublicId, x.Name, x.Active)));
        return found;
    }

    public async Task<IReadOnlyDictionary<Guid, CustomerCurrentCard>> FindCurrentCardsAsync(
        IReadOnlyCollection<Guid> publicIds, CancellationToken cancellationToken) =>
        publicIds.Count == 0
            ? new Dictionary<Guid, CustomerCurrentCard>()
            : (await sender.Send(new GetCurrentCustomersQuery(publicIds), cancellationToken))
            .ToDictionary(x => x.Key, x => new CustomerCurrentCard(x.Value.PublicId, x.Value.Name, x.Value.Active));
}
