using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;

/// <summary>A page of a client card's history, newest first (CP-002 R-07).</summary>
public sealed record GetCustomerHistoryQuery(
    Guid CustomerId,
    CustomerActor Actor,
    int Page = 1,
    int PageSize = GetCustomerHistoryQuery.DefaultPageSize) : IQuery<Result<CustomerHistoryPage>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
