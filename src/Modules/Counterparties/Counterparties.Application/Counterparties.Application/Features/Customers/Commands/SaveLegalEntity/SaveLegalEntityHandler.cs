using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using Counterparties.Domain.Customers.LegalEntities;

namespace Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;

/// <summary>Through the root under its row lock and the requestId journal, so a repeat returns the first answer.</summary>
public sealed class SaveLegalEntityHandler(ICustomerMutationStore store, TimeProvider clock)
    : ICommandHandler<SaveLegalEntityCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(SaveLegalEntityCommand command, CancellationToken cancellationToken) =>
        await store.ExecuteAsync("SaveLegalEntity", command.RequestId, command.Actor, command, async (session, ct) =>
        {
            var customer = await session.LoadAsync(command.CustomerId, ct);
            if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
            var id = CustomerLegalEntityId.FromNullable(command.LegalEntityId);
            var oldCode = customer.LegalEntities.FirstOrDefault(x => x.Id == id)?.TaxCode;
            var saved = customer.SaveLegalEntity(command.Actor.Author, command.ExpectedRevision, id, command.Input.Name,
                command.Input.TaxCode, command.Input.Iban, command.Input.Address, command.Input.IsPrimary, clock.GetUtcNow());
            if (saved.IsFailure) return saved.Error!.ToResult<CustomerDetail>();
            if (saved.Value.TaxCode is { } code && code != oldCode
                && await session.FindTaxCodeHolderAsync(code, customer.PublicId, ct) is { } holder)
                return LegalEntityErrors.TaxCodeTaken(code, holder).ToResult<CustomerDetail>();
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));
        }, cancellationToken);
}
