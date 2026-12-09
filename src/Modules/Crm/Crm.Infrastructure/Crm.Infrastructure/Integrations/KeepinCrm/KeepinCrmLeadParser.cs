using System.Text.Json;
using System.Text.Json.Nodes;
using Crm.Domain.Leads.ValueObjects;

namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// Turns a KeepinCRM GET /clients?q[lead_true]=true page into lead cards (LEAD-001 R-16). Not checked against the live
/// API, so it is tolerant: the rows are <c>items</c>, <c>data</c> or a bare array; a row without a whole-number id is
/// skipped; every other field may be missing. Name: <c>company</c>, else <c>person</c>; phones and e-mails also from
/// <c>contacts[]</c>; region: <c>region</c>, else <c>city</c>; note: <c>comment</c>, <c>note</c> or <c>description</c>.
/// </summary>
internal static class KeepinCrmLeadParser
{
    public static KeepinCrmLeadPage ParsePage(JsonNode? payload)
    {
        var items = Child(payload, "items") as JsonArray
                    ?? Child(payload, "data") as JsonArray ?? payload as JsonArray ?? [];
        var leads = new List<LeadKeepinCard>(items.Count);
        foreach (var row in items.OfType<JsonObject>())
        {
            if (!long.TryParse(Text(row["id"]), out var id) || id <= 0)
                continue;

            var phones = new List<string>();
            var emails = new List<string>();
            AddValues(phones, row["phones"]);
            AddValues(phones, row["phone"]);
            AddValues(emails, row["emails"]);
            AddValues(emails, row["email"]);
            if (row["contacts"] is JsonArray contacts)
            {
                foreach (var contact in contacts.OfType<JsonObject>())
                {
                    AddValues(phones, contact["phones"]);
                    AddValues(phones, contact["phone"]);
                    AddValues(emails, contact["emails"]);
                    AddValues(emails, contact["email"]);
                }
            }

            var company = First(row, "company", "name", "title");
            var person = First(row, "person");
            leads.Add(new LeadKeepinCard(
                id,
                company ?? person,
                company is null ? null : person,
                phones.Count == 0 ? null : string.Join(", ", phones.Distinct()),
                emails.FirstOrDefault(),
                First(row, "region", "city"),
                First(row, "comment", "note", "description")));
        }

        var totalPages = Child(Child(payload, "pagination"), "total_pages")
            is JsonValue total && total.TryGetValue<int>(out var pages) ? pages : (int?)null;
        return new KeepinCrmLeadPage(leads, items.Count, totalPages);
    }

    private static string? First(JsonObject row, params string[] keys) =>
        keys.Select(key => Text(row[key])).FirstOrDefault(value => value.Length > 0);

    private static JsonNode? Child(JsonNode? node, string key) => node is JsonObject obj ? obj[key] : null;

    private static void AddValues(List<string> target, JsonNode? value)
    {
        switch (value)
        {
            case JsonValue:
                foreach (var part in Text(value).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    target.Add(part);
                return;
            case JsonArray array:
                foreach (var item in array)
                    AddValues(target, item);
                return;
            case JsonObject obj:
                foreach (var key in new[] { "value", "phone", "number", "email" })
                    AddValues(target, obj[key]);
                return;
        }
    }

    private static string Text(JsonNode? value)
    {
        if (value is not JsonValue scalar)
            return string.Empty;
        return scalar.GetValueKind() switch
        {
            JsonValueKind.String => scalar.GetValue<string>().Trim(),
            JsonValueKind.Number => scalar.ToJsonString(),
            _ => string.Empty
        };
    }
}

/// <param name="Rows">Rows on the page, including rows skipped for a missing id.</param>
/// <param name="TotalPages">pagination.total_pages, when KeepinCRM sent it.</param>
internal sealed record KeepinCrmLeadPage(IReadOnlyList<LeadKeepinCard> Leads, int Rows, int? TotalPages);
