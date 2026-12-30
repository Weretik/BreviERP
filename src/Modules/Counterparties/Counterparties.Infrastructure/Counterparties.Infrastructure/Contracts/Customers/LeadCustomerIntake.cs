using Ardalis.Result;
using Counterparties.Application.Features.Customers.Commands.AcceptLead;
using Counterparties.Application.Features.Customers.Queries.FindLeadMatches;
using Counterparties.Application.Features.Customers.Queries.GetActiveCustomer;
using Counterparties.Application.Features.Customers.Queries.GetLeadHolder;
using Counterparties.Contracts.Customers;
using Counterparties.Contracts.Customers.Leads;
using Mediator;

namespace Counterparties.Infrastructure.Contracts.Customers;

/// <summary>Leads that become clients, for the module that keeps the leads (LEAD-003).</summary>
internal sealed class LeadCustomerIntake(ISender sender) : ILeadCustomerIntake
{
    public async Task<IReadOnlyList<LeadCustomerMatch>> FindMatchesAsync(LeadCustomerQuery query,
        CancellationToken cancellationToken) =>
        await sender.Send(new FindLeadMatchesQuery(query), cancellationToken);

    public async Task<Result<CustomerRef>> AcceptAsync(Guid? customerPublicId, LeadCustomerCard lead,
        CancellationToken cancellationToken)
    {
        var accepted = await sender.Send(new AcceptLeadCommand(customerPublicId, lead), cancellationToken);
        if (!accepted.IsSuccess) return accepted.Map(_ => default(CustomerRef)!);
        return await sender.Send(new GetActiveCustomerQuery(accepted.Value.PublicId), cancellationToken) is { } customer
            ? Result.Success(customer)
            : Result.Conflict("Картка клієнта не використовується. Позначте її активною або виберіть іншу.");
    }

    public async Task<CustomerRef?> FindHolderAsync(long leadId, CancellationToken cancellationToken) =>
        await sender.Send(new GetLeadHolderQuery(leadId), cancellationToken);
}
