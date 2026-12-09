using Counterparties.Domain.Customers;

namespace Counterparties.Application.Abstractions.Customers.Views;

public sealed record ExternalIdentityView(string Source, string Type, string ExternalId);
