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
namespace Counterparties.Application.Features.Customers.Commands.CreateCustomer;

public sealed class CreateCustomerHandler(ICustomerMutationStore store, CustomerResponsibleChoice responsibles) : ICommandHandler<CreateCustomerCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(CreateCustomerCommand command, CancellationToken cancellationToken)
    {
        return await store.ExecuteAsync("CreateCustomer", command.RequestId, command.Actor, command, async (session, ct) =>
        {

            var profile = command.Input.Profile?.ToProfile();
            if (profile is { IsFailure: true }) return profile.Error!.ToResult<CustomerDetail>();
            var responsible = await responsibles.ResolveAsync(command.Input.Responsible, null, ct);
            if (responsible is { IsFailure: true }) return responsible.Error!.ToResult<CustomerDetail>();
            var created = Customer.Create(command.Input.Kind, command.Input.DisplayName, command.Input.LegalName,
                command.Input.TaxIdentity, new UserId(command.Actor.UserId), profile: profile?.Value,
                responsible: responsible?.Value);
            if (created.IsFailure) return created.Error!.ToResult<CustomerDetail>();
            var customer = created.Value;
            if (customer.TaxIdentity is { } code
                && await session.FindTaxCodeHolderAsync(code, customer.PublicId, ct) is { } holder)
                return LegalEntityErrors.TaxCodeTaken(code, holder).ToResult<CustomerDetail>();
            foreach (var input in command.Input.ExternalIdentities)
            {
                var identity = CustomerExternalIdentity.Create(input.Source, input.Type, input.ExternalId);
                if (identity.IsFailure) return identity.Error!.ToResult<CustomerDetail>();
                var added = customer.AddExternalIdentity(identity.Value);
                if (added.IsFailure) return added.Error!.ToResult<CustomerDetail>();
            }
            session.Add(customer);
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, command.Actor));

        }, cancellationToken);
    }
}
