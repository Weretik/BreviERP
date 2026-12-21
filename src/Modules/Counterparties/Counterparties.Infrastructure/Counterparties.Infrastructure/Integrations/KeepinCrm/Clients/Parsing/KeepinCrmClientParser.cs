using System.Text.Json;
using System.Text.Json.Nodes;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using static Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing.KeepinCrmJson;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

/// <summary>
/// Turns a KeepinCRM GET /clients page (<c>{items, pagination: {total_pages}}</c>) into snapshots: id, company, person,
/// the client's own phones and e-mails, archived, the creation date, contact persons and notes (CRM-002, CP-002).
/// Field names follow KeepinCRM's published API (swaggerhub KeepInCRM/keepincrm-api 1.2-oas3, read 19.12.2026): the
/// creation date is <c>registered_at</c> (the list's filter name). Every field stays optional, older names are still read.
/// </summary>
internal static class KeepinCrmClientParser
{
    public static KeepinCrmClientPage ParsePage(JsonNode? payload)
    {
        var items = Child(payload, "items") as JsonArray ?? Child(payload, "data") as JsonArray ?? payload as JsonArray ?? [];
        var clients = new List<KeepinCrmClientSnapshot>(items.Count);
        foreach (var row in items.OfType<JsonObject>())
        {
            var id = Text(row["id"]);
            if (id.Length == 0)
                continue;

            var phones = new List<string>();
            var emails = new List<string>();
            AddValues(phones, row["phones"]);
            AddValues(phones, row["phone"]);
            AddValues(emails, row["emails"]);
            AddValues(emails, row["email"]);
            var createdAt = Date(FirstNode(row, "registered_at", "created_at", "created", "createdAt"));

            clients.Add(new KeepinCrmClientSnapshot(
                id,
                Optional(row["company"]),
                Optional(row["person"]),
                phones.Distinct().ToList(),
                emails.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
                row["archived"] is JsonValue archived && archived.GetValueKind() == JsonValueKind.True,
                createdAt,
                KeepinCrmContactParser.Parse(row),
                KeepinCrmNoteParser.Parse(row, createdAt),
                KeepinCrmProfileFields.Parse(row),
                KeepinCrmProfileFields.Responsible(row)));
        }

        var totalPages = Child(Child(payload, "pagination"), "total_pages") is JsonValue total
            && total.TryGetValue<int>(out var pages) ? pages : (int?)null;
        return new KeepinCrmClientPage(clients, items.Count, totalPages);
    }
}

/// <param name="Rows">Rows on the page, including rows skipped for a missing ID.</param>
/// <param name="TotalPages">pagination.total_pages, when KeepinCRM sent it.</param>
internal sealed record KeepinCrmClientPage(IReadOnlyList<KeepinCrmClientSnapshot> Clients, int Rows, int? TotalPages);
