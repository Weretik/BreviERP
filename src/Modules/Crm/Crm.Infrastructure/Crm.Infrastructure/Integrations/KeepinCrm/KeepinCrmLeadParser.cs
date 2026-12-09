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
        var items = KeepinCrmClientParser.Child(payload, "items") as JsonArray
                    ?? KeepinCrmClientParser.Child(payload, "data") as JsonArray ?? payload as JsonArray ?? [];
        var leads = new List<LeadKeepinCard>(items.Count);
        foreach (var row in items.OfType<JsonObject>())
        {
            if (!long.TryParse(KeepinCrmClientParser.Text(row["id"]), out var id) || id <= 0)
                continue;

            var phones = new List<string>();
            var emails = new List<string>();
            KeepinCrmClientParser.AddValues(phones, row["phones"]);
            KeepinCrmClientParser.AddValues(phones, row["phone"]);
            KeepinCrmClientParser.AddValues(emails, row["emails"]);
            KeepinCrmClientParser.AddValues(emails, row["email"]);
            if (row["contacts"] is JsonArray contacts)
            {
                foreach (var contact in contacts.OfType<JsonObject>())
                {
                    KeepinCrmClientParser.AddValues(phones, contact["phones"]);
                    KeepinCrmClientParser.AddValues(phones, contact["phone"]);
                    KeepinCrmClientParser.AddValues(emails, contact["emails"]);
                    KeepinCrmClientParser.AddValues(emails, contact["email"]);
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

        var totalPages = KeepinCrmClientParser.Child(KeepinCrmClientParser.Child(payload, "pagination"), "total_pages")
            is JsonValue total && total.TryGetValue<int>(out var pages) ? pages : (int?)null;
        return new KeepinCrmLeadPage(leads, items.Count, totalPages);
    }

    private static string? First(JsonObject row, params string[] keys) =>
        keys.Select(key => KeepinCrmClientParser.Text(row[key])).FirstOrDefault(value => value.Length > 0);
}

/// <param name="Rows">Rows on the page, including rows skipped for a missing id.</param>
/// <param name="TotalPages">pagination.total_pages, when KeepinCRM sent it.</param>
internal sealed record KeepinCrmLeadPage(IReadOnlyList<LeadKeepinCard> Leads, int Rows, int? TotalPages);
