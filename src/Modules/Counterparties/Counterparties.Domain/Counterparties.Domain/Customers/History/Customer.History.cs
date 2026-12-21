using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Domain.Customers;

/// <summary>The root writes a history line for every change of the card (CP-002 R-06).</summary>
public sealed partial class Customer
{
    private readonly List<CustomerChange> _changes = [];

    /// <summary>
    /// History lines recorded since the client was loaded. Append-only: saved with the client and never loaded with it;
    /// the card reads its history through the query side.
    /// </summary>
    public IReadOnlyCollection<CustomerChange> RecordedChanges => _changes;

    private void RecordDetails(ChangeAuthor author, string action, CustomerSnapshot? before)
    {
        var changes = CustomerChangeDiff.Details(before, Snapshot());
        if (before is not null && changes.Count == 0) return;
        _changes.Add(CustomerChange.Of(author, action, null, before is null ? [] : changes, DateTimeOffset.UtcNow));
    }

    private void RecordContact(ChangeAuthor author, CustomerContactSnapshot? before, CustomerContact contact)
    {
        var changes = CustomerChangeDiff.Contact(before, contact.Snapshot());
        if (changes.Count == 0) return;
        var action = before is null ? CustomerChangeActions.ContactAdded : CustomerChangeActions.ContactChanged;
        _changes.Add(CustomerChange.Of(author, action, contact.Name, changes, DateTimeOffset.UtcNow));
    }

    private void RecordFile(ChangeAuthor author, string action, string fileName, DateTimeOffset now) =>
        _changes.Add(CustomerChange.Of(author, action, fileName, [], now));

    /// <summary>A legal entity or an alternative name (CP-004): the history line, «Журнал дій» and a new revision.</summary>
    private void RecordName(ChangeAuthor author, string action, string name, IReadOnlyList<CustomerFieldChange> changes,
        DateTimeOffset now)
    {
        Raise(new CustomerNameChanged(this, action, name));
        _changes.Add(CustomerChange.Of(author, action, name, changes, now));
        Touch();
    }

    private void RecordMerge(ChangeAuthor author, string action, string otherName) =>
        _changes.Add(CustomerChange.Of(author, action, otherName, [], DateTimeOffset.UtcNow));
}
