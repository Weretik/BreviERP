using Counterparties.Domain.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByKeepinIds;

public sealed record KeepinCustomerLookup(string KeepinId, long Id, Guid PublicId, string DisplayName, string? TaxIdentity,
    bool Active);
