using BuildingBlocks.Domain.Entity;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;

namespace Counterparties.Domain.Customers.Notes;

/// <summary>A note of a client card, such as a KeepinCRM comment (CP-002 R-03). Changed only through the root.</summary>
public sealed class CustomerNote : BaseEntity<CustomerNoteId>
{
    public const int TextMaxLength = 4000;
    public const int SourceKeyMaxLength = 200;
    public const int AuthorMaxLength = 200;

    public Guid PublicId { get; private set; } = Guid.NewGuid();
    public CustomerId CustomerId { get; private set; }
    /// <summary>The note's key in its source, so a repeat finds it; null for a note written in Brevi.</summary>
    public string? SourceKey { get; private set; }
    public string Text { get; private set; } = null!;
    /// <summary>When it was written in its source; null when the source does not say.</summary>
    public DateTimeOffset? WrittenAt { get; private set; }
    public string? AuthorName { get; private set; }
    /// <summary>When the text was last changed in Brevi; the note then keeps its text over the KeepinCRM sync.</summary>
    public DateTimeOffset? EditedAt { get; private set; }
    public string? EditedByName { get; private set; }
    /// <summary>When the note was deleted in Brevi; the row stays so the sync does not bring it back.</summary>
    public DateTimeOffset? DeletedAt { get; private set; }
    public string? DeletedByName { get; private set; }

    public bool IsDeleted => DeletedAt is not null;

    /// <summary>Changed or deleted in Brevi: the KeepinCRM sync leaves it as it is.</summary>
    public bool KeptByBrevi => EditedAt is not null || DeletedAt is not null;

    private CustomerNote() { }

    internal static DomainResult<CustomerNote> FromSource(string sourceKey, string text, DateTimeOffset? writtenAt,
        string? authorName)
    {
        var key = CustomerText.Required(sourceKey, SourceKeyMaxLength, "sourceKey");
        if (key.IsFailure) return key.Error!;
        var note = new CustomerNote { SourceKey = key.Value };
        var revised = note.Revise(text, writtenAt, authorName);
        return revised.IsFailure ? revised.Error! : note;
    }

    /// <summary>A note written in Brevi; it has no source key.</summary>
    internal static DomainResult<CustomerNote> Write(string text, DateTimeOffset writtenAt, string authorName)
    {
        var note = new CustomerNote();
        var revised = note.Revise(text, writtenAt, authorName);
        return revised.IsFailure ? revised.Error! : note;
    }

    internal bool Same(string text, DateTimeOffset? writtenAt, string? authorName) =>
        Text == Clean(text, TextMaxLength) && WrittenAt == writtenAt && AuthorName == Clean(authorName, AuthorMaxLength);

    internal DomainResult Revise(string text, DateTimeOffset? writtenAt, string? authorName)
    {
        var cleanText = CustomerText.Required(Clean(text, TextMaxLength), TextMaxLength, "text");
        if (cleanText.IsFailure) return cleanText.Error!;
        Text = cleanText.Value;
        WrittenAt = writtenAt;
        AuthorName = Clean(authorName, AuthorMaxLength);
        return DomainResult.Success();
    }

    /// <summary>
    /// «Редагувати» in Brevi (правка 19.12 п.3): a new text; the date written and the author stay, the editor is kept.
    /// </summary>
    internal DomainResult<string> Edit(string text, string editorName, DateTimeOffset now)
    {
        var cleanText = CustomerText.Required(Clean(text, TextMaxLength), TextMaxLength, "text");
        if (cleanText.IsFailure) return cleanText.Error!;
        var before = Text;
        Text = cleanText.Value;
        EditedAt = now;
        EditedByName = Clean(editorName, AuthorMaxLength);
        return before;
    }

    /// <summary>«Видалити» in Brevi: hidden from the card for good, kept as a row for the sync and the history.</summary>
    internal void Delete(string byName, DateTimeOffset now)
    {
        DeletedAt ??= now;
        DeletedByName ??= Clean(byName, AuthorMaxLength);
    }

    internal void MoveTo(CustomerId customerId) => CustomerId = customerId;

    /// <summary>Trimmed and cut to the limit: a long KeepinCRM text is kept rather than rejected.</summary>
    private static string? Clean(string? value, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return text.Length <= max ? text : text[..max].TrimEnd();
    }
}
