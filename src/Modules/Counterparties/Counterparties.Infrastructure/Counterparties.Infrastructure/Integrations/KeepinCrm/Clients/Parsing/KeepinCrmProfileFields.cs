using System.Text.Json.Nodes;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using static Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing.KeepinCrmJson;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

/// <summary>
/// «Вид діяльності» and «Кількість працівників» among a client's <c>custom_fields</c> (a list of <c>{name, value}</c>
/// or a map), found by the name in Ukrainian or Russian; a range such as «40–100» is kept as written (CP-002 R-09); and
/// the client's main responsible (CP-002 R-10).
/// </summary>
internal static class KeepinCrmProfileFields
{
    private static readonly string[] ActivityWords = ["діяльн", "деятельн"];
    private static readonly string[] EmployeeWords = ["працівник", "співробітник", "сотрудник", "работник"];

    public static KeepinCrmClientProfile? Parse(JsonObject row)
    {
        string? activity = null;
        string? employees = null;
        foreach (var (name, value) in Fields(row["custom_fields"]))
        {
            var key = name.Trim().ToLowerInvariant();
            if (activity is null && ActivityWords.Any(key.Contains)) activity = value;
            else if (employees is null && EmployeeWords.Any(key.Contains)) employees = value;
        }

        return activity is null && employees is null ? null : new KeepinCrmClientProfile(activity, employees);
    }

    /// <summary>The name of the client's <c>main_responsible</c>; null when it has none (CP-002 R-10).</summary>
    public static string? Responsible(JsonObject row) =>
        row["main_responsible"] is JsonObject responsible ? First(responsible, "name", "full_name") : null;

    private static IEnumerable<(string Name, string Value)> Fields(JsonNode? fields)
    {
        switch (fields)
        {
            case JsonArray array:
                foreach (var field in array.OfType<JsonObject>())
                    if (First(field, "name", "title", "label", "key") is { } name && Value(field["value"]) is { } value)
                        yield return (name, value);
                break;
            case JsonObject map:
                foreach (var (name, node) in map)
                    if (Value(node) is { } value)
                        yield return (name, value);
                break;
        }
    }

    private static string? Value(JsonNode? value)
    {
        if (value is not JsonArray array) return Optional(value);
        var parts = array.Select(Optional).OfType<string>().ToArray();
        return parts.Length == 0 ? null : string.Join(", ", parts);
    }
}
