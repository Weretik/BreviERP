using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;

namespace Counterparties.Application.Features.Customers.Commands.RemoveLegalEntity;

/// <summary>«Видалити» a legal entity of the card; documents keep the name and code they were made with (CP-004 R-05).</summary>
public sealed record RemoveLegalEntityCommand(Guid CustomerId, Guid LegalEntityId, long ExpectedRevision, Guid RequestId,
    CustomerActor Actor) : ICommand<Result<CustomerDetail>>;
