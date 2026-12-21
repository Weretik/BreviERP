using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.RemoveCustomerAlias;

/// <summary>«Видалити» an alternative name of the card (CP-004 R-02).</summary>
public sealed record RemoveCustomerAliasCommand(Guid CustomerId, Guid AliasId, long ExpectedRevision, Guid RequestId,
    CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
