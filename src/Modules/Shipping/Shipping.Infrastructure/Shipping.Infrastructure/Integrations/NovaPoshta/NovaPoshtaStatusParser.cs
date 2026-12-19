using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Shipping.Domain.Shipments.Tracking;

namespace Shipping.Infrastructure.Integrations.NovaPoshta;

/// <summary>
/// Reads the <c>data</c> of <c>TrackingDocument.getStatusDocuments</c> (SHP-001 R-06): number, status code and text, the
/// planned delivery day and when the recipient took the parcel. Dates come in several formats and in Kyiv time; one
/// that is not understood is left empty rather than failing the whole answer.
/// </summary>
internal static class NovaPoshtaStatusParser
{
    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd HH:mm:ss", "dd-MM-yyyy HH:mm:ss", "dd.MM.yyyy HH:mm:ss", "yyyy-MM-dd", "dd-MM-yyyy", "dd.MM.yyyy"
    ];

    private static readonly TimeZoneInfo Kyiv = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv");

    public static Dictionary<string, WaybillStatus> Parse(JsonNode? body)
    {
        var result = new Dictionary<string, WaybillStatus>(StringComparer.Ordinal);
        if (body?["data"] is not JsonArray items) return result;
        foreach (var item in items.OfType<JsonObject>())
        {
            var number = Text(item["Number"]);
            if (string.IsNullOrWhiteSpace(number)) continue;
            var scheduled = Date(Text(item["ScheduledDeliveryDate"]));
            var received = Date(Text(item["RecipientDateTime"])) ?? Date(Text(item["ActualDeliveryDate"]));
            var code = Text(item["StatusCode"]);
            result[number.Trim()] = new WaybillStatus(code, Text(item["Status"]),
                scheduled is { } day ? DateOnly.FromDateTime(day.DateTime) : null,
                TrackingStates.Of(code ?? string.Empty) == TrackingState.Received ? received : null);
        }

        return result;
    }

    /// <summary>The <c>errors</c> Nova Poshta returned, joined; null when there are none.</summary>
    public static string? Errors(JsonNode? body)
    {
        if (body?["errors"] is not JsonArray errors) return null;
        var texts = errors.Select(Text).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
        return texts.Count == 0 ? null : string.Join("; ", texts);
    }

    private static DateTimeOffset? Date(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        if (!DateTime.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None,
                out var local)) return null;
        return new DateTimeOffset(local, Kyiv.GetUtcOffset(local));
    }

    private static string? Text(JsonNode? node) => node switch
    {
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        JsonValue value => value.ToJsonString(),
        _ => null
    };
}
