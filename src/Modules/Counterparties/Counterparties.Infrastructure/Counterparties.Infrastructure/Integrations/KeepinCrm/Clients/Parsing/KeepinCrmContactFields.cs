using System.Text.Json.Nodes;
using static Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing.KeepinCrmJson;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

/// <summary>
/// The custom fields of a KeepinCRM contact (<c>custom_fields[{name, value}]</c>, CP-002 R-02): «Посада» becomes the
/// contact's position, every other filled field a line of the client's note «Додаткові поля».
/// </summary>
internal static class KeepinCrmContactFields
{
    private const string PositionField = "Посада";

    public static string? Position(JsonObject contact) =>
        Fields(contact).Where(x => IsPosition(x.Name)).Select(x => x.Value).FirstOrDefault();

    /// <summary>«Ім'я — Поле: значення» for every filled field except the position.</summary>
    public static IEnumerable<string> Lines(JsonObject contact)
    {
        var name = First(contact, "fullname", "person", "name", "full_name") ?? "Контакт";
        return Fields(contact).Where(x => !IsPosition(x.Name)).Select(x => $"{name} — {x.Name}: {x.Value}");
    }

    private static IEnumerable<(string Name, string Value)> Fields(JsonObject contact)
    {
        if (contact["custom_fields"] is not JsonArray fields) yield break;
        foreach (var field in fields.OfType<JsonObject>())
            if (First(field, "name", "title", "label") is { } name && Optional(field["value"]) is { } value)
                yield return (name, value);
    }

    private static bool IsPosition(string name) => string.Equals(name.Trim(), PositionField, StringComparison.OrdinalIgnoreCase);
}
