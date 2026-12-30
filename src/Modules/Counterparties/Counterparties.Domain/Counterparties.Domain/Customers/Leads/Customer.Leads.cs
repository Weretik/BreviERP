using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.ExternalIdentities;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Leads;
using Counterparties.Domain.Customers.Profile;

namespace Counterparties.Domain.Customers;

/// <summary>A lead turned into this client (LEAD-003).</summary>
public sealed partial class Customer
{
    /// <summary>
    /// The card's own responsible stays when a lead comes with another manager. A temporary decision (LEAD-003 D-1):
    /// this is the only place that makes it.
    /// </summary>
    private bool KeepsResponsibleOverLead => ResponsibleUserId is not null || ResponsibleName is not null;

    /// <summary>
    /// Takes the lead: remembers it, adds a contact with the phones and e-mails the card does not have yet, and takes
    /// the lead's manager when the card has no responsible. Nothing of the card is replaced.
    /// </summary>
    public DomainResult AcceptLead(ChangeAuthor author, LeadOrigin origin, string company, string contactName,
        IReadOnlyCollection<CustomerChannel> channels, CustomerResponsible? responsible, DateTimeOffset now)
    {
        if (MergedIntoId is not null) return CustomerErrors.Stale();
        if (!Active) return CustomerErrors.LeadCardInactive();
        var remembered = Remember(LeadOrigin.Source, origin.LeadId);
        if (remembered.IsSuccess && origin.KeepinId is { } keepinId) remembered = Remember(LeadOrigin.KeepinSource, keepinId);
        if (remembered.IsFailure) return remembered;

        var own = Contacts.SelectMany(x => x.Channels).ToArray();
        var missing = channels.Where(x => !own.Any(y => y.Covers(x))).Take(CustomerErrors.MaxChannels).ToArray();
        if (missing.Length > 0)
        {
            var saved = SaveContact(author, Revision, null, contactName, null, true, !Contacts.Any(x => x.IsPrimary), missing);
            if (saved.IsFailure) return saved.Error!;
        }

        if (responsible is { } manager && !KeepsResponsibleOverLead)
        {
            var revised = Revise(author, Revision, Kind, DisplayName, LegalName, TaxIdentity, Active, responsible: manager);
            if (revised.IsFailure) return revised;
        }

        _changes.Add(CustomerChange.Of(author, CustomerChangeActions.LeadAccepted, company, [], now));
        Touch();
        return DomainResult.Success();
    }

    private DomainResult Remember(string source, string id)
    {
        if (ExternalIdentities.Any(x => x.Source == source && x.Type == LeadOrigin.Type && x.ExternalId == id))
            return DomainResult.Success();
        var identity = CustomerExternalIdentity.Create(source, LeadOrigin.Type, id);
        return identity.IsFailure ? identity.Error! : AddExternalIdentity(identity.Value);
    }
}
