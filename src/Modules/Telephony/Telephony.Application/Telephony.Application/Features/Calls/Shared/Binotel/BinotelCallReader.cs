namespace Telephony.Application.Features.Calls.Shared.Binotel;

/// <summary>
/// One call of Binotel («callDetails» of the webhook, or one entry of a call list) read into <see cref="CallFacts"/>
/// (TEL-001 R-01). Numbers may come as text; only <c>generalCallID</c>, <c>startTime</c> and <c>callType</c> are
/// required here, the call's own rules check the rest.
/// </summary>
public static class BinotelCallReader
{
    public sealed record ReadCall(CallFacts? Facts, string? CompanyId, string? Error);

    public static ReadCall Read(BinotelFields call)
    {
        var companyId = call.Text("companyID");
        var id = call.Number("generalCallID") ?? 0;
        if (id <= 0) return new ReadCall(null, companyId, CallErrors.BinotelIdInvalid.Message);
        var start = call.Number("startTime") ?? 0;
        if (start <= 0)
            return new ReadCall(null, companyId, $"#{id}: {CallErrors.StartRequired.Message}");
        var direction = call.Number("callType") switch
        {
            0 => CallDirection.Incoming,
            1 => CallDirection.Outgoing,
            _ => (CallDirection?)null
        };
        if (direction is null) return new ReadCall(null, companyId, $"#{id}: {CallErrors.DirectionInvalid.Message}");

        var facts = new CallFacts(id, DateTimeOffset.FromUnixTimeSeconds(start), direction.Value,
            call.Text("disposition"), call.Text("externalNumber"), call.Text("internalNumber"),
            call.Text("employeeData.name"), Seconds(call.Number("waitsec")), Seconds(call.Number("billsec")));
        return new ReadCall(facts, companyId, null);
    }

    private static int Seconds(long? value) => value is { } seconds ? (int)Math.Clamp(seconds, -1, int.MaxValue) : 0;
}
