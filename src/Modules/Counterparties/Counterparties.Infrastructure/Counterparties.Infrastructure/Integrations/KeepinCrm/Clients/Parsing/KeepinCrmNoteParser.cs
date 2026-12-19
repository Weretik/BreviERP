using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using static Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing.KeepinCrmJson;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

/// <summary>
/// The notes of a client row (CP-002 R-03): the comment (dated with the client's creation), every entry of
/// <c>comments[]</c> and <c>notes[]</c> when a row carries them, and one note «Додаткові поля». KeepinCRM's published
/// API has no read of a client's journal of notes (only POST /clients/{id}/comments), so the comment is all it gives.
/// </summary>
internal static class KeepinCrmNoteParser
{
    public static IReadOnlyList<KeepinCrmNoteSnapshot> Parse(JsonObject row, DateTimeOffset? clientCreatedAt)
    {
        var notes = new List<KeepinCrmNoteSnapshot>();
        if (First(row, "comment", "note", "description") is { } comment)
            notes.Add(new KeepinCrmNoteSnapshot("comment", comment, clientCreatedAt, null));

        foreach (var list in new[] { row["comments"], row["notes"] }.OfType<JsonArray>())
        foreach (var item in list)
            if (Entry(item) is { } note && notes.All(x => x.Key != note.Key))
                notes.Add(note);

        if (Fields(row) is { } fields)
            notes.Add(new KeepinCrmNoteSnapshot("fields", fields, null, null));
        return notes;
    }

    private static KeepinCrmNoteSnapshot? Entry(JsonNode? item)
    {
        if (item is JsonValue && Optional(item) is { } plain)
            return new KeepinCrmNoteSnapshot("note:h" + Hash(plain), plain, null, null);
        if (item is not JsonObject obj || First(obj, "text", "body", "comment", "content", "note", "description") is not { } text)
            return null;
        var key = Optional(obj["id"]) is { } id ? "note:" + id : "note:h" + Hash(text);
        var author = First(obj, "author", "user_name", "author_name")
                     ?? (obj["user"] is JsonObject user ? First(user, "name", "full_name", "email") : null);
        return new KeepinCrmNoteSnapshot(key, text, Date(FirstNode(obj, "created_at", "created", "date")), author);
    }

    /// <summary>
/// «Джерело», «Відповідальний у KeepinCRM», «Теги», one «Назва: значення» line per filled custom field and one
/// «Контакт — Назва: значення» per filled contact field other than the position; null when there are none.
/// </summary>
    private static string? Fields(JsonObject row)
    {
        var lines = new List<string>();
        var source = row["source"] is JsonObject sourceObject ? First(sourceObject, "name", "title") : Optional(row["source"]);
        if (source is not null) lines.Add("Джерело: " + source);
        if (row["main_responsible"] is JsonObject responsible && First(responsible, "name", "full_name") is { } owner)
            lines.Add("Відповідальний у KeepinCRM: " + owner);
        if (Value(row["tag_names"]) is { } tags) lines.Add("Теги: " + tags);
        switch (row["custom_fields"])
        {
            case JsonArray array:
                foreach (var field in array.OfType<JsonObject>())
                    Add(lines, First(field, "name", "title", "label", "key"), Value(field["value"]));
                break;
            case JsonObject map:
                foreach (var (name, value) in map)
                    Add(lines, name, Value(value));
                break;
        }

        if (FirstNode(row, "contacts", "contacts_attributes") is JsonArray contacts)
            lines.AddRange(contacts.OfType<JsonObject>().SelectMany(KeepinCrmContactFields.Lines));
        return lines.Count == 0 ? null : string.Join('\n', lines);
    }

    private static void Add(List<string> lines, string? name, string? value)
    {
        if (name is not null && value is not null) lines.Add($"{name}: {value}");
    }

    private static string? Value(JsonNode? value)
    {
        if (value is not JsonArray array) return Optional(value);
        var parts = array.Select(Optional).OfType<string>().ToArray();
        return parts.Length == 0 ? null : string.Join(", ", parts);
    }

    private static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
