using System.Text.Json.Nodes;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using static Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing.KeepinCrmJson;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

/// <summary>
/// The contact persons of a client row: <c>contacts[]</c>, else <c>contacts_attributes[]</c> (CP-002 R-02). KeepinCRM names a
/// contact <c>fullname</c> and keeps its position as the custom field «Посада».
/// </summary>
internal static class KeepinCrmContactParser
{
    /// <returns>Null when the row has neither field, so the sync retires no contact.</returns>
    public static IReadOnlyList<KeepinCrmContactSnapshot>? Parse(JsonObject row)
    {
        if (FirstNode(row, "contacts", "contacts_attributes") is not JsonArray contacts) return null;
        var result = new List<KeepinCrmContactSnapshot>(contacts.Count);
        foreach (var contact in contacts.OfType<JsonObject>())
        {
            var phones = new List<string>();
            var emails = new List<string>();
            AddValues(phones, contact["phones"]);
            AddValues(phones, contact["phone"]);
            AddValues(emails, contact["emails"]);
            AddValues(emails, contact["email"]);
            result.Add(new KeepinCrmContactSnapshot(
                Optional(contact["id"]),
                First(contact, "fullname", "person", "name", "full_name"),
                First(contact, "position", "post", "job_title") ?? KeepinCrmContactFields.Position(contact),
                phones.Distinct().ToList(),
                emails.Distinct(StringComparer.OrdinalIgnoreCase).ToList()));
        }

        return result;
    }
}
