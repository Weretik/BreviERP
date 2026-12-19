using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

/// <summary>
/// One projection without tracking. A channel typed with several numbers («050 111 22 33, 067 444 55 66») gives each
/// number apart, so a call from or to any of them is found.
/// </summary>
public sealed class GetCustomerPhonesHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomerPhonesQuery, IReadOnlyList<string>?>
{
    public async ValueTask<IReadOnlyList<string>?> Handle(GetCustomerPhonesQuery query,
        CancellationToken cancellationToken) =>
        await repository.FirstOrDefaultAsync(new CustomerPhonesSpec(query.PublicId), cancellationToken) is { } phones
            ? phones.SelectMany(PhoneChannelNumbers.Split).Distinct(StringComparer.Ordinal).ToArray()
            : null;
}
