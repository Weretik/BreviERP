using Counterparties.Application.Abstractions.Customers;
namespace Counterparties.Application.Features.Customers.Queries.GetCustomers;

public sealed record GetCustomersQuery(CustomerActor Actor, string? Search, bool? Active, int Page = 1, int PageSize = 25)
    : IQuery<PagedResult<IReadOnlyList<CustomerSummary>>>;
