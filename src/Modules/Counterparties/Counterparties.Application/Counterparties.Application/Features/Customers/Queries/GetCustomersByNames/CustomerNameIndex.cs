using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Aliases;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

/// <summary>Finds cards by any of their company names; a name of a merged client finds the card it now lives in.</summary>
internal sealed class CustomerNameIndex
{
    private readonly ILookup<string, NamedCard> _known;

    public CustomerNameIndex(IReadOnlyCollection<CustomerNamesRow> rows)
    {
        var byId = rows.ToDictionary(row => row.Id);
        _known = rows.SelectMany(row => Named(row, CardOf(row, byId))).ToLookup(named => named.Company.Name);
    }

    public IReadOnlyList<CustomerNamesRow> CardsNamed(CompanyNameKey company) =>
        _known[company.Name].Where(named => named.Company.Matches(company)).Select(named => named.Card)
            .DistinctBy(card => card.Id).ToList();

    private static IEnumerable<NamedCard> Named(CustomerNamesRow row, CustomerNamesRow card) =>
        new[] { row.DisplayName, row.LegalName }.OfType<string>().Concat(row.LegalEntities).Concat(row.Aliases)
            .Select(CompanyNameKey.From).OfType<CompanyNameKey>().Select(company => new NamedCard(company, card));

    /// <summary>The card a merged client now lives in; a merge chain is short, the step limit stops a broken loop.</summary>
    private static CustomerNamesRow CardOf(CustomerNamesRow row, IReadOnlyDictionary<CustomerId, CustomerNamesRow> byId)
    {
        for (var step = 0; step < 10 && row.MergedIntoId is { } next && byId.TryGetValue(next, out var into); step++)
            row = into;
        return row;
    }

    private sealed record NamedCard(CompanyNameKey Company, CustomerNamesRow Card);
}
