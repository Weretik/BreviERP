using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Contracts.Customers.Leads;

namespace Counterparties.Application.Features.Customers.Commands.AcceptLead;

/// <summary>A lead becomes a client (LEAD-003): on the chosen card, or on a new one when no card is chosen.</summary>
public sealed record AcceptLeadCommand(Guid? CustomerId, LeadCustomerCard Lead) : ICommand<Result<CustomerDetail>>;
