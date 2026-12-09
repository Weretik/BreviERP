using Ardalis.Result;
using Counterparties.Application.Features.Customers.Queries.GetCustomers;

namespace Counterparties.Api.Endpoints.Customers.GetCustomers;

/// <summary>One page of customers: <c>{ value, pagedInfo }</c>, as every paged list.</summary>
internal sealed record CrmCustomerPageResponse(IReadOnlyList<CustomerSummary> Value, PagedInfo PagedInfo);
