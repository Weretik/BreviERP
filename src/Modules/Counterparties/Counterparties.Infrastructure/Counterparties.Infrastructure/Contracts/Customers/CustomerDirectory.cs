using Counterparties.Contracts.Customers;
using Mediator;
using Counterparties.Application.Features.Customers.Queries.GetActiveCustomer;
using Counterparties.Application.Features.Customers.Queries.GetCustomerInternalId;
using Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;
using Counterparties.Application.Features.Customers.Queries.GetCustomerLookup;
using Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByKeepinIds;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

namespace Counterparties.Infrastructure.Contracts.Customers;

/// <summary>«Клієнти» for other modules through the Counterparties customer queries.</summary>
internal sealed class CustomerDirectory(ISender sender) : ICustomerDirectory
{
    public async Task<CustomerPage> SearchAsync(string? search, IReadOnlyCollection<Guid>? ids, bool activeOnly,
        int page, int pageSize, CancellationToken cancellationToken)
    {
        if (ids is { Count: 0 }) return new CustomerPage([], 0);
        var result = await sender.Send(new GetCustomerLookupQuery(search, ids, activeOnly, page, pageSize),
            cancellationToken);
        return new CustomerPage(result.Items.Select(Info).ToArray(), result.Total);
    }

    public async Task<IReadOnlyList<CustomerInfo>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
        CancellationToken cancellationToken)
    {
        if (keepinIds.Count == 0) return [];
        var rows = await sender.Send(new GetCustomersByKeepinIdsQuery(keepinIds), cancellationToken);
        return rows.Select(x => new CustomerInfo(x.PublicId, x.DisplayName, x.TaxIdentity, x.Active, x.KeepinId))
            .ToArray();
    }

    public async Task<long?> FindInternalIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        publicId == Guid.Empty ? null : await sender.Send(new GetCustomerInternalIdQuery(publicId), cancellationToken);

    public async Task<IReadOnlyList<string>?> FindPhoneNumbersAsync(Guid publicId, CancellationToken cancellationToken) =>
        publicId == Guid.Empty ? null : await sender.Send(new GetCustomerPhonesQuery(publicId), cancellationToken);

    public async Task<CustomerRef?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        publicId == Guid.Empty ? null : await sender.Send(new GetActiveCustomerQuery(publicId), cancellationToken);

    public async Task<IReadOnlyDictionary<string, CustomerRef>> FindActiveByKeepinIdsAsync(
        IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken)
    {
        if (keepinIds.Count == 0) return new Dictionary<string, CustomerRef>();
        var rows = await sender.Send(new GetCustomersByKeepinIdsQuery(keepinIds), cancellationToken);
        return rows.Where(x => x.Active).ToDictionary(x => x.KeepinId, x => new CustomerRef(x.Id, x.PublicId, x.DisplayName));
    }

    public async Task<IReadOnlyDictionary<string, CustomerRef>> FindActiveByNamesAsync(IReadOnlyCollection<string> names,
        CancellationToken cancellationToken)
    {
        if (names.Count == 0) return new Dictionary<string, CustomerRef>();
        var rows = await sender.Send(new GetCustomersByNamesQuery(names), cancellationToken);
        return rows.ToDictionary(x => x.Key, x => new CustomerRef(x.Value.Id, x.Value.PublicId, x.Value.DisplayName),
            StringComparer.Ordinal);
    }

    public async Task<CustomerLinkKeys?> FindLinkKeysAsync(Guid publicId, CancellationToken cancellationToken) =>
        publicId == Guid.Empty || await sender.Send(new GetCustomerLinkKeysQuery(publicId), cancellationToken) is not { } row
            ? null
            : new CustomerLinkKeys(row.InternalIds, row.PublicIds, row.Names);

    private static CustomerInfo Info(CustomerLookup x) => new(x.PublicId, x.DisplayName, x.TaxIdentity, x.Active);
}
