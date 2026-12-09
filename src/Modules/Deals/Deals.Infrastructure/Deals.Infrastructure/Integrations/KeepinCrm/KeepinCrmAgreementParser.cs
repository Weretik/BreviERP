using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;

namespace Deals.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Turns a KeepinCRM GET /agreements page (<c>{agreements | items, pagination: {total_pages}}</c>) into agreements. Every
/// field but the id may be missing or null, and numbers may come as text; jobs (lines) are read when the list sends them.
/// </summary>
internal static class KeepinCrmAgreementParser
{
    public static KeepinCrmAgreementPage ParsePage(JsonNode? payload)
    {
        var items = Child(payload, "agreements") as JsonArray ?? Child(payload, "items") as JsonArray
            ?? Child(payload, "data") as JsonArray ?? payload as JsonArray ?? [];
        var agreements = new List<KeepinCrmAgreement>(items.Count);
        foreach (var row in items.OfType<JsonObject>())
        {
            if (Long(row["id"]) is not { } id) continue;
            var client = row["client"] as JsonObject;
            agreements.Add(new KeepinCrmAgreement(
                id,
                Text(row["title"]) ?? Text(row["name"]),
                Number(row["total"]),
                Text(row["currency"]) ?? Name(row["currency"], "code"),
                Name(row["stage"]),
                Name(row["funnel"]),
                Name(row["main_responsible"]) ?? Name(row["responsible"]),
                Text(client?["id"]) ?? Text(row["client_id"]),
                Text(client?["company"]) ?? Text(client?["person"]) ?? Text(client?["name"]),
                Text(row["comment"]) ?? Text(row["description"]),
                Name(row["result"]) ?? (IsTrue(row["archived"]) ? "archived" : null),
                Date(row["created_at"]),
                Date(row["updated_at"]),
                Date(row["closed_at"]) ?? Date(row["finished_at"]),
                Jobs(row["jobs"])));
        }

        var totalPages = Long(Child(Child(payload, "pagination"), "total_pages")) is { } pages ? (int)pages : (int?)null;
        return new KeepinCrmAgreementPage(agreements, items.Count, totalPages);
    }

    private static List<KeepinCrmAgreementJob> Jobs(JsonNode? value) =>
        (value as JsonArray ?? []).OfType<JsonObject>()
        .Select(job => new KeepinCrmAgreementJob(
            Text(job["title"]) ?? Text(job["name"]) ?? Name(job["product"], "title"),
            Text(job["sku"]),
            Number(job["amount"]) ?? Number(job["quantity"]),
            Number(job["price"]),
            Number(job["total"])))
        .ToList();

    private static JsonNode? Child(JsonNode? node, string key) => node is JsonObject obj ? obj[key] : null;

    /// <summary>The text of a value, or of its <paramref name="key"/> when it is an object (stage, funnel, person).</summary>
    private static string? Name(JsonNode? value, string key = "name") =>
        value is JsonObject obj ? Text(obj[key]) ?? Text(obj["title"]) : Text(value);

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

    private static decimal? Number(JsonNode? value)
    {
        if (value is not JsonValue scalar) return null;
        if (scalar.GetValueKind() == JsonValueKind.Number) return scalar.GetValue<decimal>();
        var text = Text(value)?.Replace(" ", string.Empty).Replace(' '.ToString(), string.Empty).Replace(',', '.');
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private static long? Long(JsonNode? value) =>
        Number(value) is { } number && number == decimal.Truncate(number) && number >= long.MinValue
        && number <= long.MaxValue
            ? (long)number
            : null;

    private static DateTimeOffset? Date(JsonNode? value) =>
        DateTimeOffset.TryParse(Text(value), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date)
            ? date.ToUniversalTime()
            : null;

    private static bool IsTrue(JsonNode? value) =>
        value is JsonValue scalar && (scalar.GetValueKind() == JsonValueKind.True
                                      || string.Equals(Text(value), "true", StringComparison.OrdinalIgnoreCase));
}

/// <param name="Rows">Rows on the page, including rows skipped for a missing id.</param>
/// <param name="TotalPages">pagination.total_pages, when KeepinCRM sent it.</param>
internal sealed record KeepinCrmAgreementPage(IReadOnlyList<KeepinCrmAgreement> Agreements, int Rows, int? TotalPages);
