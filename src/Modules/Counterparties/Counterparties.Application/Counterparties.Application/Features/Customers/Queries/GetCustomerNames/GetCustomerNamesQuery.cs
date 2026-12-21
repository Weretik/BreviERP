using Counterparties.Application.Abstractions.Customers.Views.Names;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerNames;

/// <summary>«Юридичні особи та назви» of a client, for its card and for the forms that choose who paid or received (CP-004 R-08).</summary>
public sealed record GetCustomerNamesQuery(Guid CustomerId) : IQuery<Result<CustomerNamesView>>;
