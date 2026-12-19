namespace Shipping.Domain.Shipments.Tracking;

/// <summary>
/// Nova Poshta status codes (API 2.0 <c>TrackingDocument.getStatusDocuments</c>, field <c>StatusCode</c>) and their
/// group (SHP-001 R-05). An unknown code is <see cref="TrackingState.Other"/>: the card shows Nova Poshta's own text.
/// </summary>
public static class TrackingStates
{
    private static readonly Dictionary<string, TrackingState> ByCode = new(StringComparer.Ordinal)
    {
        // 1 «Відправник самостійно створив цю накладну…», 12 «Нова Пошта комплектує ваше відправлення».
        ["1"] = TrackingState.Created, ["12"] = TrackingState.Created,
        ["2"] = TrackingState.Deleted,
        ["3"] = TrackingState.NotFound,
        // 4, 41 in the sender's city; 5 on the way; 6 in the recipient's city; 101 on the way to the recipient;
        // 104 address changed; 111 delivery attempt failed; 112 delivery date moved.
        ["4"] = TrackingState.InTransit, ["41"] = TrackingState.InTransit, ["5"] = TrackingState.InTransit,
        ["6"] = TrackingState.InTransit, ["101"] = TrackingState.InTransit, ["104"] = TrackingState.InTransit,
        ["111"] = TrackingState.InTransit, ["112"] = TrackingState.InTransit,
        // 7 arrived at the branch, 8 put into a parcel locker.
        ["7"] = TrackingState.AtBranch, ["8"] = TrackingState.AtBranch,
        // 9 received; 10, 11 received and the money transfer is paid; 106 received with a return document.
        ["9"] = TrackingState.Received, ["10"] = TrackingState.Received, ["11"] = TrackingState.Received,
        ["106"] = TrackingState.Received,
        // 102, 103, 108 refused by the recipient; 105 storage ended (goes back).
        ["102"] = TrackingState.Returned, ["103"] = TrackingState.Returned, ["108"] = TrackingState.Returned,
        ["105"] = TrackingState.Returned
    };

    public static TrackingState Of(string? code) =>
        code is null ? TrackingState.Other : ByCode.GetValueOrDefault(code.Trim(), TrackingState.Other);

    public static bool IsFinal(TrackingState state) =>
        state is TrackingState.Received or TrackingState.Returned or TrackingState.Deleted;
}
