using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Shared.Inputs;

public sealed record ExternalIdentityInput(string Source, string Type, string ExternalId);
