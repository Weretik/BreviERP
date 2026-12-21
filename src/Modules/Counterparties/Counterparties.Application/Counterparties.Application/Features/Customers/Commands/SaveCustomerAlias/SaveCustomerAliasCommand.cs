using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.SaveCustomerAlias;

/// <summary>Adds an alternative name to the card (<paramref name="AliasId"/> is null) or changes it (CP-004 R-02).</summary>
public sealed record SaveCustomerAliasCommand(Guid CustomerId, Guid? AliasId, string Name, long ExpectedRevision, Guid RequestId,
    CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
