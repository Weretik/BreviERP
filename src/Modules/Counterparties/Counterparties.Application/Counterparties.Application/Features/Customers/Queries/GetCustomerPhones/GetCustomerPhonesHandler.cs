using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

/// <summary>One projection without tracking: the normalized values of the client's phone channels.</summary>
public sealed class GetCustomerPhonesHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomerPhonesQuery, IReadOnlyList<string>?>
{
    public async ValueTask<IReadOnlyList<string>?> Handle(GetCustomerPhonesQuery query,
        CancellationToken cancellationToken) =>
        await repository.FirstOrDefaultAsync(new CustomerPhonesSpec(query.PublicId), cancellationToken) is { } phones
            ? phones.Distinct(StringComparer.Ordinal).ToArray()
            : null;
}
