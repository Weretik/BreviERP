using Counterparties.Application.Abstractions.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerEmails;

public sealed class GetCustomerEmailsHandler(ICustomerReadRepository repository)
    : IQueryHandler<GetCustomerEmailsQuery, CustomerEmailsRow?>
{
    public async ValueTask<CustomerEmailsRow?> Handle(GetCustomerEmailsQuery query, CancellationToken cancellationToken) =>
        await repository.FirstOrDefaultAsync(new CustomerEmailsSpec(query.PublicId, query.Actor), cancellationToken) is { } row
            ? row with { Emails = row.Emails.Select(x => x.ToLowerInvariant()).Distinct(StringComparer.Ordinal).ToArray() }
            : null;
}
