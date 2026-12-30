using Counterparties.Application.Abstractions.Customers;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByEmails;

public sealed class GetCustomersByEmailsHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomersByEmailsQuery, IReadOnlyList<CustomerByEmailRow>>
{
    public async ValueTask<IReadOnlyList<CustomerByEmailRow>> Handle(GetCustomersByEmailsQuery query,
        CancellationToken cancellationToken)
    {
        var normalized = query.Emails.Select(CustomerText.Normalize).Distinct(StringComparer.Ordinal).ToList();
        var found = await repository.ListAsync(new CustomersByEmailsSpec(normalized), cancellationToken);
        return found.SelectMany(x => x.Emails.Distinct(StringComparer.Ordinal)
                .Select(email => new CustomerByEmailRow(email.ToLowerInvariant(), x.PublicId, x.Name, x.Active)))
            .ToArray();
    }
}
