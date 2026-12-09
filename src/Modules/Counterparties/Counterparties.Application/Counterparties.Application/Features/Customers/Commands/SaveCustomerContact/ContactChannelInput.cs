using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Commands.SaveCustomerContact;

public sealed record ContactChannelInput(string Kind, string Value);
