using BuildingBlocks.Application;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Application.Features.Customers.Shared.Mapping;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Contracts.Customers.Leads;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Leads;
using Counterparties.Domain.Customers.LegalEntities;
using Counterparties.Domain.Customers.Profile;

namespace Counterparties.Application.Features.Customers.Commands.AcceptLead;

/// <summary>
/// Runs under the requestId journal. The lead is held for the transaction, so two people turning one lead into a client
/// get one card. A phone or e-mail that breaks the card's rules is left out: it stays readable on the lead.
/// </summary>
public sealed class AcceptLeadHandler(ICustomerMutationStore store, CustomerResponsibleChoice responsibles, TimeProvider clock)
    : ICommandHandler<AcceptLeadCommand, Result<CustomerDetail>>
{
    public async ValueTask<Result<CustomerDetail>> Handle(AcceptLeadCommand command, CancellationToken cancellationToken)
    {
        var lead = command.Lead;
        // Every manager may turn any lead into a client, also on a card of somebody else (LEAD-003 R-01).
        var actor = new CustomerActor(lead.ActorUserId, IsAdmin: true);
        var author = ChangeAuthor.Staff(new UserId(lead.ActorUserId));
        return await store.ExecuteAsync("AcceptLead", lead.RequestId, actor, command, async (session, ct) =>
        {
            var origin = LeadOrigin.Create(lead.LeadId, lead.KeepinClientId);
            if (origin.IsFailure) return origin.Error!.ToResult<CustomerDetail>();
            if (await session.FindLeadHolderAsync(origin.Value.LeadId, ct) is { } holder)
                return command.CustomerId is null || command.CustomerId == holder.PublicId
                    ? Result.Success(CustomerDetailMapper.Map(holder, actor))
                    : CustomerErrors.LeadTaken(holder.DisplayName).ToResult<CustomerDetail>();

            var found = await FindOrCreateAsync(session, command, author, ct);
            if (found.IsFailure) return found.Error!.ToResult<CustomerDetail>();
            var customer = found.Value;

            var responsible = customer.Responsible == CustomerResponsible.None
                ? await responsibles.ResolveAsync(new CustomerResponsibleInput(lead.ResponsibleUserId), customer, ct)
                : null;
            if (responsible is { IsFailure: true }) return responsible.Error!.ToResult<CustomerDetail>();
            var contactName = string.IsNullOrWhiteSpace(lead.ContactName) ? lead.Company : lead.ContactName;
            var accepted = customer.AcceptLead(author, origin.Value, lead.Company, contactName, Channels(lead),
                responsible?.Value, clock.GetUtcNow());
            if (accepted.IsFailure) return accepted.Error!.ToResult<CustomerDetail>();
            await session.FlushAsync(ct);
            return Result.Success(CustomerDetailMapper.Map(customer, actor));
        }, cancellationToken);
    }

    /// <summary>The chosen card, or a new one that its responsible may open.</summary>
    private static async Task<DomainResult<Customer>> FindOrCreateAsync(ICustomerWriteSession session,
        AcceptLeadCommand command, ChangeAuthor author, CancellationToken cancellationToken)
    {
        if (command.CustomerId is { } id)
            return await session.LoadAsync(id, cancellationToken) is { } card ? card : CustomerErrors.LeadCardInactive();

        var lead = command.Lead;
        var created = Customer.Create("organization", lead.Company, null, lead.TaxCode, new UserId(lead.ResponsibleUserId), author);
        if (created.IsFailure) return created;
        if (created.Value.TaxIdentity is { } code
            && await session.FindTaxCodeHolderAsync(code, created.Value.PublicId, cancellationToken) is { } holder)
            return LegalEntityErrors.TaxCodeTaken(code, holder);
        session.Add(created.Value);
        return created;
    }

    private static CustomerChannel[] Channels(LeadCustomerCard lead) =>
        lead.Phones.Select(x => CustomerChannel.Create("phone", x))
            .Concat(lead.Emails.Select(x => CustomerChannel.Create("email", x)))
            .Where(x => x.IsSuccess).Select(x => x.Value)
            .DistinctBy(x => (x.Kind, x.NormalizedValue)).ToArray();
}
