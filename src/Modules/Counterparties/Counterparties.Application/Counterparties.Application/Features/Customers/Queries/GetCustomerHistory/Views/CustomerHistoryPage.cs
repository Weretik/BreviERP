namespace Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;

public sealed record CustomerHistoryPage(IReadOnlyList<CustomerChangeView> Items, int Total, int Page, int PageSize);
