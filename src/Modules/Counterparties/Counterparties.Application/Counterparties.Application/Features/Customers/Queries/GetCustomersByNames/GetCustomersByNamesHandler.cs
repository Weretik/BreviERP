using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Aliases;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

public sealed class GetCustomersByNamesHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomersByNamesQuery, IReadOnlyDictionary<string, NamedCustomer>>
{
    public async ValueTask<IReadOnlyDictionary<string, NamedCustomer>> Handle(GetCustomersByNamesQuery query,
        CancellationToken cancellationToken)
    {
        var wanted = query.Names.Distinct(StringComparer.Ordinal)
            .Select(x => (Name: x, Key: CompanyNameKey.From(x))).Where(x => x.Key is not null).ToList();
        var found = new Dictionary<string, NamedCustomer>(StringComparer.Ordinal);
        if (wanted.Count == 0) return found;

        var rows = await repository.ListAsync(new CustomerNamesSpec(), cancellationToken);
        var byId = rows.ToDictionary(x => x.Id);
        var known = rows.SelectMany(row => NamesOf(row).Select(name => (Key: CompanyNameKey.From(name), Row: row)))
            .Where(x => x.Key is not null)
            .ToLookup(x => x.Key!.Value.Name, x => (Key: x.Key!.Value, Card: CardOf(x.Row, byId)));

        foreach (var (name, key) in wanted)
        {
            var cards = known[key!.Value.Name].Where(x => x.Key.Matches(key.Value)).Select(x => x.Card)
                .DistinctBy(x => x.Id).Take(2).ToList();
            if (cards is [{ Active: true } card])
                found[name] = new NamedCustomer(card.Id.Value, card.PublicId, card.DisplayName);
        }

        return found;
    }

    private static IEnumerable<string> NamesOf(CustomerNamesRow row) =>
        new[] { row.DisplayName, row.LegalName }.OfType<string>().Concat(row.LegalEntities).Concat(row.Aliases);

    /// <summary>The card a merged client now lives in; a merge chain is short, the step limit stops a broken loop.</summary>
    private static CustomerNamesRow CardOf(CustomerNamesRow row, IReadOnlyDictionary<CustomerId, CustomerNamesRow> byId)
    {
        for (var step = 0; step < 10 && row.MergedIntoId is { } next && byId.TryGetValue(next, out var into); step++)
            row = into;
        return row;
    }
}
