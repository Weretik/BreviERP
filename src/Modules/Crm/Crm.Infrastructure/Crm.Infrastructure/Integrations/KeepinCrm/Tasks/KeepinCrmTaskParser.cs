using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;

namespace Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

/// <summary>
/// Turns a KeepinCRM GET /tasks page (<c>{items | tasks, pagination: {total_pages}}</c>) into tasks (TSK-002 R-02). Every
/// field but the id may be missing or null, numbers and flags may come as text; people and the client may be objects
/// or bare values.
/// </summary>
internal static class KeepinCrmTaskParser
{
    public static KeepinCrmTaskPage ParsePage(JsonNode? payload)
    {
        var items = Child(payload, "items") as JsonArray ?? Child(payload, "tasks") as JsonArray
            ?? Child(payload, "data") as JsonArray ?? payload as JsonArray ?? [];
        var tasks = new List<KeepinCrmTask>(items.Count);
        foreach (var row in items.OfType<JsonObject>())
        {
            if (Long(row["id"]) is not { } id || id <= 0) continue;
            tasks.Add(new KeepinCrmTask(
                id,
                Text(row["title"]) ?? Text(row["name"]),
                Text(row["comment"]) ?? Text(row["description"]),
                IsTrue(row["important"]),
                Date(row["deadline_at"]) ?? Date(row["deadline"]),
                Date(row["completed_at"]),
                Date(row["created_at"]),
                (row["client"] is JsonObject client ? Long(client["id"]) : Long(row["client"])) ?? Long(row["client_id"]),
                row["agreement"] is JsonObject agreement
                    ? Text(agreement["title"]) ?? Text(agreement["name"]) ?? (Long(agreement["id"]) is { } deal ? $"#{deal}" : null)
                    : null,
                Person(row["main_responsible"]) ?? Person(row["responsible"]),
                Person(row["creator"]) ?? Person(row["author"])));
        }

        var totalPages = Long(Child(Child(payload, "pagination"), "total_pages")) is { } pages ? (int)pages : (int?)null;
        return new KeepinCrmTaskPage(tasks, items.Count, totalPages);
    }

    private static KeepinCrmPerson? Person(JsonNode? value)
    {
        if (value is JsonObject obj)
        {
            var name = Text(obj["name"]) ?? Text(obj["full_name"]);
            var email = Text(obj["email"]);
            return name is null && email is null ? null : new KeepinCrmPerson(name, email);
        }

        return Text(value) is { } text ? new KeepinCrmPerson(text, null) : null;
    }

    private static JsonNode? Child(JsonNode? node, string key) => node is JsonObject obj ? obj[key] : null;

    private static string? Text(JsonNode? value)
    {
        if (value is not JsonValue scalar) return null;
        var text = scalar.GetValueKind() switch
        {
            JsonValueKind.String => scalar.GetValue<string>().Trim(),
            JsonValueKind.Number => scalar.ToJsonString(),
            _ => string.Empty
        };
        return text.Length == 0 ? null : text;
    }

    private static long? Long(JsonNode? value) =>
        long.TryParse(Text(value), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static DateTimeOffset? Date(JsonNode? value) =>
        DateTimeOffset.TryParse(Text(value), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
            ? date.ToUniversalTime()
            : null;

    private static bool IsTrue(JsonNode? value) =>
        value is JsonValue scalar && (scalar.GetValueKind() == JsonValueKind.True
                                      || Text(value) is "1" || string.Equals(Text(value), "true",
                                          StringComparison.OrdinalIgnoreCase));
}

/// <param name="Rows">Rows on the page, including rows skipped for a missing id.</param>
/// <param name="TotalPages">pagination.total_pages, when KeepinCRM sent it.</param>
internal sealed record KeepinCrmTaskPage(IReadOnlyList<KeepinCrmTask> Tasks, int Rows, int? TotalPages);
