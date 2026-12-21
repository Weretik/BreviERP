using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.ExternalIdentities;
using Counterparties.Domain.Customers.LegalEntities;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using BuildingBlocks.Application;
namespace Counterparties.Application.Features.Customers.Commands.ReviseCustomer;

public sealed class ReviseCustomerHandler(ICustomerMutationStore store, CustomerResponsibleChoice responsibles) : ICommandHandler<ReviseCustomerCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(ReviseCustomerCommand command, CancellationToken cancellationToken)
    {
        return await store.ExecuteAsync("ReviseCustomer", command.RequestId, command.Actor, command, async (session, ct) =>
        {

            var customer = await session.LoadAsync(command.CustomerId, ct);
            if (customer is null || !command.Actor.CanAccess(customer)) return Result.NotFound();
            var profile = command.Input.Profile?.ToProfile();
            if (profile is { IsFailure: true }) return profile.Error!.ToResult<CustomerDetail>();
            var responsible = await responsibles.ResolveAsync(command.Input.Responsible, customer, ct);
            if (responsible is { IsFailure: true }) return responsible.Error!.ToResult<CustomerDetail>();
            var oldCode = customer.TaxIdentity;
            var revised = customer.Revise(command.Actor.Author, command.ExpectedRevision, command.Input.Kind, command.Input.DisplayName,
                command.Input.LegalName, command.Input.TaxIdentity, command.Active, profile?.Value, responsible?.Value);
            if (revised.IsFailure) return revised.Error!.ToResult<CustomerDetail>();
            if (customer.TaxIdentity is { } code && code != oldCode
                && await session.FindTaxCodeHolderAsync(code, customer.PublicId, ct) is { } holder)
                return LegalEntityErrors.TaxCodeTaken(code, holder).ToResult<CustomerDetail>();
            foreach (var input in command.Input.ExternalIdentities)
            {
                var identity = CustomerExternalIdentity.Create(input.Source, input.Type, input.ExternalId);
                if (identity.IsFailure) return identity.Error!.ToResult<CustomerDetail>();
                var known = identity.Value;
                if (customer.ExternalIdentities.Any(x => x.Source == known.Source && x.Type == known.Type && x.ExternalId == known.ExternalId))
                    continue;
                var added = customer.AddExternalIdentity(known);
                if (added.IsFailure) return added.Error!.ToResult<CustomerDetail>();
            }
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));

        }, cancellationToken);
    }
}
