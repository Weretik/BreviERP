using Counterparties.Domain.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByKeepinIds;

internal sealed record KeepinCustomerRow(long Id, Guid PublicId, string DisplayName, string? TaxIdentity, bool Active,
    List<string> KeepinIds);
