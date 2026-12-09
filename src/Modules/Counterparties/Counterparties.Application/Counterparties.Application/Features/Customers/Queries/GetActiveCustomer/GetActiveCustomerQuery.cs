using Counterparties.Contracts.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetActiveCustomer;

/// <summary>
/// The active, not merged client with this public id, for a module that links its record to a client (КП, task,
/// embroidery calculation); null when there is none. Every client, without the manager's access rule.
/// </summary>
public sealed record GetActiveCustomerQuery(Guid PublicId) : IQuery<CustomerRef?>;
