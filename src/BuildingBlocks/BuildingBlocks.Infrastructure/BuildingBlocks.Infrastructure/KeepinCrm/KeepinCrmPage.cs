using System.Text.Json.Nodes;

namespace BuildingBlocks.Infrastructure.KeepinCrm;

/// <summary>One KeepinCRM page: its JSON, or the Ukrainian reason it could not be read (ending «Дані в Brevi не змінено.»).</summary>
public sealed record KeepinCrmPage(JsonNode? Payload, string? Failure)
{
    public bool IsAvailable => Failure is null;

    public static KeepinCrmPage Read(JsonNode? payload) => new(payload, null);

    public static KeepinCrmPage Unavailable(string failure) => new(null, failure);
}
