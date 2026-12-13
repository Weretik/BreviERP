using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Domain.Customers;

/// <summary>Notes of the card (CP-002 R-03): from KeepinCRM by source key, never deleted by the sync.</summary>
public sealed partial class Customer
{
    public const int MaxNotes = 500;

    private readonly List<CustomerNote> _notes = [];
    public IReadOnlyCollection<CustomerNote> Notes => _notes;

    /// <summary>Adds the source note once and follows a changed text; true when anything changed.</summary>
    public DomainResult<bool> KeepSourceNote(string sourceKey, string text, DateTimeOffset? writtenAt, string? authorName)
    {
        var note = Notes.FirstOrDefault(x => x.SourceKey == sourceKey);
        if (note is not null)
        {
            if (note.Same(text, writtenAt, authorName)) return false;
            var revised = note.Revise(text, writtenAt, authorName);
            return revised.IsFailure ? revised.Error! : true;
        }

        if (Notes.Count >= MaxNotes) return CustomerErrors.TooManyNotes();
        var created = CustomerNote.FromSource(sourceKey, text, writtenAt, authorName);
        if (created.IsFailure) return created.Error!;
        _notes.Add(created.Value);
        return true;
    }
}
