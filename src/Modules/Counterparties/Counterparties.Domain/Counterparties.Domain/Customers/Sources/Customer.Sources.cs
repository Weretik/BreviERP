using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Sources;

namespace Counterparties.Domain.Customers;

/// <summary>
/// Data that comes from KeepinCRM (CP-002 R-01–R-05). The source keys are opaque here; Application builds them.
/// Brevi edits win: a client or contact whose values no longer match what the sync last wrote is left as it is.
/// </summary>
public sealed partial class Customer
{
    /// <summary>What the sync last wrote into name, kind and active; null when it never did.</summary>
    public SourceFingerprint? SourceFingerprint { get; private set; }

    /// <summary>
    /// Takes the client's creation date in its source when it is earlier than the stored one and not in the future (R-01).
    /// Not a change of the card: no revision and no history line.
    /// </summary>
    public bool KeepOriginalCreation(DateTimeOffset createdAt, DateTimeOffset now)
    {
        if (createdAt >= CreatedAt || createdAt > now) return false;
        CreatedAt = createdAt;
        return true;
    }

    public DomainResult<SourceSyncOutcome> SyncDetails(string kind, string name, bool active)
    {
        if (SourceFingerprint is { } last && last != DetailsFingerprint(Kind, DisplayName, Active))
            return SourceSyncOutcome.KeptBreviEdit;
        var target = DetailsFingerprint(kind, name, active);
        if (Kind == kind && DisplayName == name && Active == active)
        {
            SourceFingerprint = target;
            return SourceSyncOutcome.Unchanged;
        }

        var revised = Revise(ChangeAuthor.KeepinCrm, Revision, kind, name, LegalName, TaxIdentity, active);
        if (revised.IsFailure) return revised.Error!;
        SourceFingerprint = DetailsFingerprint(Kind, DisplayName, Active);
        return SourceSyncOutcome.Changed;
    }

    /// <param name="preferPrimary">Make a new contact primary when the client has no active primary contact.</param>
    public DomainResult<SourceSyncOutcome> SyncContact(string sourceKey, string name, string? position,
        IReadOnlyList<CustomerChannel> channels, bool preferPrimary)
    {
        var contact = Contacts.FirstOrDefault(x => x.SourceKey == sourceKey);
        if (contact is not null && contact.IsEditedSinceSync()) return SourceSyncOutcome.KeptBreviEdit;
        if (contact is not null && contact.Matches(name, position, true, channels))
        {
            contact.MarkSynced();
            return SourceSyncOutcome.Unchanged;
        }

        var primary = contact?.IsPrimary ?? (preferPrimary && !Contacts.Any(x => x.Active && x.IsPrimary));
        var saved = SaveContact(ChangeAuthor.KeepinCrm, Revision, contact?.PublicId, name, position, true, primary, channels);
        if (saved.IsFailure) return saved.Error!;
        saved.Value.LinkSource(sourceKey);
        return SourceSyncOutcome.Changed;
    }

    /// <summary>Marks not used the active source contacts under <paramref name="keyPrefix"/> that KeepinCRM no longer sends.</summary>
    public IReadOnlyList<SourceSyncOutcome> RetireSourceContacts(string keyPrefix, IReadOnlySet<string> seenKeys)
    {
        var outcomes = new List<SourceSyncOutcome>();
        foreach (var contact in Contacts.Where(x => x.Active && x.SourceKey is { } key
                     && key.StartsWith(keyPrefix, StringComparison.Ordinal) && !seenKeys.Contains(key)).ToArray())
        {
            if (contact.IsEditedSinceSync())
            {
                outcomes.Add(SourceSyncOutcome.KeptBreviEdit);
                continue;
            }

            var saved = SaveContact(ChangeAuthor.KeepinCrm, Revision, contact.PublicId, contact.Name, contact.Position,
                false, false, contact.Channels.ToArray());
            if (saved.IsFailure) continue;
            contact.MarkSynced();
            outcomes.Add(SourceSyncOutcome.Changed);
        }

        return outcomes;
    }

    private static SourceFingerprint DetailsFingerprint(string kind, string name, bool active) =>
        Sources.SourceFingerprint.Of(kind, name, active ? "1" : "0");
}
