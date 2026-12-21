using Counterparties.Application.Abstractions.Customers.Staff;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerResponsibles;

/// <summary>The staff accounts «Відповідальний менеджер» of a client may name (CP-002 R-10), by name.</summary>
public sealed record GetCustomerResponsiblesQuery : IQuery<IReadOnlyList<CustomerStaffMember>>;
