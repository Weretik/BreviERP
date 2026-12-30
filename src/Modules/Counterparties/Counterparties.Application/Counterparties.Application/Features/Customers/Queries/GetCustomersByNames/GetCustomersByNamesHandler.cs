using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers.Aliases;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;

public sealed class GetCustomersByNamesHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomersByNamesQuery, IReadOnlyDictionary<string, NamedCustomer>>
{
    public async ValueTask<IReadOnlyDictionary<string, NamedCustomer>> Handle(GetCustomersByNamesQuery query,
        CancellationToken cancellationToken)
    {
        var wanted = query.Names.Distinct(StringComparer.Ordinal)
            .Select(name => (Name: name, Company: CompanyNameKey.From(name))).Where(x => x.Company is not null).ToList();
        var found = new Dictionary<string, NamedCustomer>(StringComparer.Ordinal);
        if (wanted.Count == 0) return found;

        var index = new CustomerNameIndex(await repository.ListAsync(new CustomerNamesSpec(), cancellationToken));
        foreach (var (name, company) in wanted)
        {
            if (index.CardsNamed(company!.Value) is [{ Active: true } card])
                found[name] = new NamedCustomer(card.Id.Value, card.PublicId, card.DisplayName);
        }

        return found;
    }
}
