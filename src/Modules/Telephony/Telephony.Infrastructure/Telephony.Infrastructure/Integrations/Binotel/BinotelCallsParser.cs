using System.Text.Json.Nodes;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Features.Calls.Shared.Binotel;
using Telephony.Domain.Calls;

namespace Telephony.Infrastructure.Integrations.Binotel;

/// <summary>
/// Reads the answer of <c>stats/incoming-calls-for-period</c> or <c>stats/outgoing-calls-for-period</c>: <c>callDetails</c>
/// is an object keyed by generalCallID, or an empty array when there are no calls. A call without <c>callType</c> takes
/// the list's own (0 incoming, 1 outgoing). A call that cannot be read is skipped with its reason; the rest are kept.
/// </summary>
internal static class BinotelCallsParser
{
    public static BinotelCallsRead Parse(JsonNode? answer, string listCallType)
    {
        var details = answer?["callDetails"];
        IEnumerable<JsonNode?> entries = details switch
        {
            JsonObject obj => obj.Select(x => x.Value),
            JsonArray array => array,
            null => [],
            _ => throw new FormatException("callDetails is neither an object nor an array.")
        };

        var calls = new List<CallFacts>();
        var skipped = new List<string>();
        foreach (var entry in entries)
        {
            if (entry is not JsonObject call) continue;
            var fields = (JsonObject)call.DeepClone();
            if (fields["callType"] is null) fields["callType"] = listCallType;
            var read = BinotelCallReader.Read(BinotelFields.FromJson(fields));
            if (read.Facts is { } facts) calls.Add(facts);
            else skipped.Add(read.Error!);
        }

        return new BinotelCallsRead(calls, skipped, null);
    }
}
