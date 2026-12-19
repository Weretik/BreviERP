using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Notes;

namespace Counterparties.Domain.Customers;

/// <summary>
/// Notes of the card (CP-002 R-03): from KeepinCRM by source key, never deleted by the sync, and notes a manager adds in
/// Brevi with its date and author (19.12.2026).
/// </summary>
public sealed partial class Customer
{
    public const int MaxNotes = 500;

    private readonly List<CustomerNote> _notes = [];
    public IReadOnlyCollection<CustomerNote> Notes => _notes;

    /// <summary>The notes the card shows: not deleted.</summary>
    public IReadOnlyCollection<CustomerNote> ActiveNotes => _notes.Where(x => !x.IsDeleted).ToArray();

    /// <summary>Adds the source note once and follows a changed text; true when anything changed.</summary>
    public DomainResult<bool> KeepSourceNote(string sourceKey, string text, DateTimeOffset? writtenAt, string? authorName)
    {
        var note = Notes.FirstOrDefault(x => x.SourceKey == sourceKey);
        if (note is not null)
        {
            if (note.KeptByBrevi) return false;
            if (note.Same(text, writtenAt, authorName)) return false;
            var revised = note.Revise(text, writtenAt, authorName);
            return revised.IsFailure ? revised.Error! : true;
        }

        if (ActiveNotes.Count >= MaxNotes) return CustomerErrors.TooManyNotes();
        var created = CustomerNote.FromSource(sourceKey, text, writtenAt, authorName);
        if (created.IsFailure) return created.Error!;
        _notes.Add(created.Value);
        return true;
    }

    /// <summary>A note written in Brevi: its text, when and by whom. Not on a merged card; the card's revision stays.</summary>
    public DomainResult<CustomerNote> AddNote(string text, string authorName, DateTimeOffset writtenAt)
    {
        if (MergedIntoId is not null) return CustomerErrors.Stale();
        if (ActiveNotes.Count >= MaxNotes) return CustomerErrors.TooManyNotes();
        var created = CustomerNote.Write(text, writtenAt, authorName);
        if (created.IsFailure) return created.Error!;
        _notes.Add(created.Value);
        return created.Value;
    }

    /// <summary>
    /// «Редагувати» a note (правка 19.12 п.3): its date and author stay; the history keeps the old and the new text.
    /// </summary>
    public DomainResult<CustomerNote> EditNote(ChangeAuthor author, Guid notePublicId, string text, string editorName,
        DateTimeOffset now)
    {
        if (MergedIntoId is not null) return CustomerErrors.Stale();
        var note = ActiveNotes.FirstOrDefault(x => x.PublicId == notePublicId);
        if (note is null) return CustomerErrors.NoteNotFound();
        var edited = note.Edit(text, editorName, now);
        if (edited.IsFailure) return edited.Error!;
        if (edited.Value != note.Text)
            _changes.Add(CustomerChange.Of(author, CustomerChangeActions.NoteChanged, null,
                [new CustomerFieldChange("Нотатка", edited.Value, note.Text)], now));
        return note;
    }

    /// <summary>«Видалити» a note, a right of its own (правка 19.12 п.3); the history keeps its text.</summary>
    public DomainResult<CustomerNote> RemoveNote(ChangeAuthor author, Guid notePublicId, string byName,
        DateTimeOffset now)
    {
        if (MergedIntoId is not null) return CustomerErrors.Stale();
        var note = ActiveNotes.FirstOrDefault(x => x.PublicId == notePublicId);
        if (note is null) return CustomerErrors.NoteNotFound();
        note.Delete(byName, now);
        _changes.Add(CustomerChange.Of(author, CustomerChangeActions.NoteRemoved, null,
            [new CustomerFieldChange("Нотатка", note.Text, null)], now));
        return note;
    }
}
