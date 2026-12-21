using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;

/// <summary>Adds a legal entity to the card (<paramref name="LegalEntityId"/> is null) or changes it (CP-004 R-01).</summary>
public sealed record SaveLegalEntityCommand(Guid CustomerId, Guid? LegalEntityId, LegalEntityInput Input, long ExpectedRevision, Guid RequestId,
    CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
