namespace Shipping.Domain.Shipments.Tracking;

/// <summary>
/// What Nova Poshta says about one waybill (SHP-001 R-05): its status code and text, the planned delivery date and when
/// the recipient took it. Texts are cut to the column lengths.
/// </summary>
public readonly record struct WaybillStatus
{
    public const int CodeMaxLength = 10;
    public const int TextMaxLength = 300;

    public WaybillStatus(string? code, string? text, DateOnly? scheduledOn, DateTimeOffset? receivedAt)
    {
        Code = Cut(code, CodeMaxLength) ?? string.Empty;
        Text = Cut(text, TextMaxLength);
        ScheduledOn = scheduledOn;
        ReceivedAt = receivedAt;
    }

    public string Code { get; }
    public string? Text { get; }
    public DateOnly? ScheduledOn { get; }
    public DateTimeOffset? ReceivedAt { get; }

    public TrackingState State => TrackingStates.Of(Code);

    private static string? Cut(string? value, int max)
    {
        var text = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        return text is { Length: > 0 } && text.Length > max ? text[..max] : text;
    }
}
