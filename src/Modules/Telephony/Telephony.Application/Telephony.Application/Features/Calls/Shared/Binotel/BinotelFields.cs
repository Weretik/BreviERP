using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Telephony.Application.Features.Calls.Shared.Binotel;

/// <summary>
/// Binotel's fields as one flat, case-insensitive map of dotted paths («callDetails.employeeData.name»), the same for a
/// JSON body and for a form Binotel posts as <c>callDetails[employeeData][name]=…</c> (TEL-001 R-03). Arrays become
/// indexes («historyData.0.…»).
/// </summary>
public sealed class BinotelFields
{
    private readonly Dictionary<string, string> _values;

    private BinotelFields(Dictionary<string, string> values) => _values = values;

    public static BinotelFields FromJson(JsonNode? node)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        Flatten(node, string.Empty, values);
        return new BinotelFields(values);
    }

    /// <summary>Form pairs: «a[b][c]» becomes «a.b.c»; a repeated key keeps its last value.</summary>
    public static BinotelFields FromForm(IEnumerable<KeyValuePair<string, string?>> pairs)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in pairs)
        {
            if (value is null) continue;
            var path = key.Replace("][", ".", StringComparison.Ordinal).Replace("[", ".", StringComparison.Ordinal)
                .TrimEnd(']');
            values[path] = value;
        }

        return new BinotelFields(values);
    }

    public string? Text(string path) =>
        _values.TryGetValue(path, out var value) && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    /// <summary>A whole number that may come as text («125», «125.0»); null when missing or not a number.</summary>
    public long? Number(string path) =>
        Text(path) is { } text && decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var value)
            ? (long)decimal.Truncate(value)
            : null;

    /// <summary>The fields under <paramref name="prefix"/>, with the prefix taken off.</summary>
    public BinotelFields Under(string prefix)
    {
        var start = prefix + ".";
        return new BinotelFields(_values.Where(x => x.Key.StartsWith(start, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(x => x.Key[start.Length..], x => x.Value, StringComparer.OrdinalIgnoreCase));
    }

    private static void Flatten(JsonNode? node, string path, Dictionary<string, string> values)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var (key, child) in obj) Flatten(child, Join(path, key), values);
                break;
            case JsonArray array:
                for (var i = 0; i < array.Count; i++)
                    Flatten(array[i], Join(path, i.ToString(CultureInfo.InvariantCulture)), values);
                break;
            case JsonValue value when path.Length > 0:
                values[path] = value.GetValueKind() == JsonValueKind.String
                    ? value.GetValue<string>()
                    : value.ToJsonString();
                break;
        }
    }

    private static string Join(string path, string key) => path.Length == 0 ? key : $"{path}.{key}";
}
