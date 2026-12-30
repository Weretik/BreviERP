using System.Text.Json.Serialization;

namespace Correspondence.Infrastructure.Integrations.Gmail.Letters;

/// <summary>A message of the Gmail API (<c>users.messages.get</c>), only what is read.</summary>
internal sealed record GmailMessage(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("labelIds")] IReadOnlyList<string>? LabelIds,
    [property: JsonPropertyName("snippet")] string? Snippet,
    [property: JsonPropertyName("internalDate")] string? InternalDate,
    [property: JsonPropertyName("payload")] GmailPart? Payload);

/// <summary>A MIME part; <c>partId</c> is stable, <c>attachmentId</c> changes with every read.</summary>
internal sealed record GmailPart(
    [property: JsonPropertyName("partId")] string? PartId,
    [property: JsonPropertyName("mimeType")] string? MimeType,
    [property: JsonPropertyName("filename")] string? FileName,
    [property: JsonPropertyName("headers")] IReadOnlyList<GmailHeader>? Headers,
    [property: JsonPropertyName("body")] GmailBody? Body,
    [property: JsonPropertyName("parts")] IReadOnlyList<GmailPart>? Parts)
{
    public string Header(string name) =>
        Headers?.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))?.Value ?? string.Empty;

    public bool Is(string mimeType) => string.Equals(MimeType, mimeType, StringComparison.OrdinalIgnoreCase);

    /// <summary>A file, not a text of the letter: it has a name, or is a letter attached whole.</summary>
    public bool IsFile => (!string.IsNullOrEmpty(FileName) || Is("message/rfc822"))
                          && (Body?.AttachmentId is not null || Body?.Data is not null);

    /// <summary>This part and all parts inside, except those of an attached letter.</summary>
    public IEnumerable<GmailPart> All() => Is("message/rfc822") ? [this] : (Parts ?? []).SelectMany(x => x.All()).Prepend(this);
}

internal sealed record GmailHeader(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("value")] string? Value);

internal sealed record GmailBody(
    [property: JsonPropertyName("attachmentId")] string? AttachmentId,
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("data")] string? Data);

internal sealed record GmailMessageList(
    [property: JsonPropertyName("messages")] IReadOnlyList<GmailMessageRef>? Messages,
    [property: JsonPropertyName("nextPageToken")] string? NextPageToken);

internal sealed record GmailMessageRef([property: JsonPropertyName("id")] string? Id);
