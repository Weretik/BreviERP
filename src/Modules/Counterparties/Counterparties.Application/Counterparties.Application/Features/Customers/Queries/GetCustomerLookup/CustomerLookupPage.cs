using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerLookup;

public sealed record CustomerLookupPage(IReadOnlyList<CustomerLookup> Items, int Total);
