using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Counterparties.Infrastructure.Integrations.KeepinCrm.Clients.Parsing;

/// <summary>Reading loosely typed KeepinCRM JSON: text, lists of values, the first present key, dates.</summary>
internal static class KeepinCrmJson
{
    public static JsonNode? Child(JsonNode? node, string key) => node is JsonObject obj ? obj[key] : null;

    /// <summary>The first key of <paramref name="keys"/> that holds a non-empty text.</summary>
    public static string? First(JsonObject row, params string[] keys) =>
        keys.Select(key => Optional(row[key])).FirstOrDefault(x => x is not null);

    /// <summary>The first key of <paramref name="keys"/> that is present at all.</summary>
    public static JsonNode? FirstNode(JsonObject row, params string[] keys) =>
        keys.Select(key => row[key]).FirstOrDefault(x => x is not null);

    public static void AddValues(List<string> target, JsonNode? value)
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

    public static string Text(JsonNode? value)
    {
        if (value is not JsonValue scalar)
            return string.Empty;
        return scalar.GetValueKind() switch
        {
            JsonValueKind.String => scalar.GetValue<string>().Trim(),
            JsonValueKind.Number => scalar.ToJsonString(),
            JsonValueKind.True => "так",
            JsonValueKind.False => "ні",
            _ => string.Empty
        };
    }

    public static string? Optional(JsonNode? value) => Text(value) is { Length: > 0 } text ? text : null;

    /// <summary>An ISO date and time (a date without a zone is UTC), or Unix seconds; null when it is neither.</summary>
    public static DateTimeOffset? Date(JsonNode? value)
    {
        if (value is not JsonValue scalar) return null;
        if (scalar.GetValueKind() == JsonValueKind.Number && scalar.TryGetValue<long>(out var seconds) && seconds > 0)
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        return DateTimeOffset.TryParse(Text(value), CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var moment)
            ? moment
            : null;
    }
}
