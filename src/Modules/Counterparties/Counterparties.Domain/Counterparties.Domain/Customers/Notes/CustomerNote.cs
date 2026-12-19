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

    internal void MoveTo(CustomerId customerId) => CustomerId = customerId;

    /// <summary>Trimmed and cut to the limit: a long KeepinCRM text is kept rather than rejected.</summary>
    private static string? Clean(string? value, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text)) return null;
        return text.Length <= max ? text : text[..max].TrimEnd();
    }
}
