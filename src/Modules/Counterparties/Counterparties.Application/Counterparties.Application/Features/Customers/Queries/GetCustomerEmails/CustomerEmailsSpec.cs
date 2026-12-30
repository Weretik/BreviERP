using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerEmails;

/// <summary>E-mail channels of every contact (active or not) under the card's own access rule.</summary>
internal sealed class CustomerEmailsSpec : SingleResultSpecification<Customer, CustomerEmailsRow>
{
    public CustomerEmailsSpec(Guid publicId, CustomerActor actor)
    {
        Query.AsNoTracking().AsSplitQuery().Where(x => x.PublicId == publicId && x.MergedIntoId == null
                                                       && (actor.IsAdmin || x.OwnerId == new UserId(actor.UserId)));
        Query.Select(x => new CustomerEmailsRow(
            x.ExternalIdentities
                .Where(i => i.Source == KeepinCrmClientIdentity.Source && i.Type == KeepinCrmClientIdentity.Type)
                .Select(i => i.ExternalId).ToList(),
            x.Contacts.SelectMany(c => c.Channels).Where(c => c.Kind == "email").Select(c => c.NormalizedValue).ToList()));
    }
}
