namespace Shipping.Domain.Shipments;

/// <summary>
/// The number of a Nova Poshta express waybill (ТТН, «експрес-накладна»): 14 digits (SHP-001 R-03). Spaces and dashes
/// a person copies from the cabinet are dropped: «20 4501 2345 6789» is 20450123456789.
/// </summary>
public readonly record struct WaybillNumber
{
    public const int Length = 14;

    private WaybillNumber(string value) => Value = value;

    public string Value { get; }

    public static DomainResult<WaybillNumber> Create(string? value)
    {
        var text = new string((value ?? string.Empty).Where(c => !char.IsWhiteSpace(c) && c != '-').ToArray());
        return text.Length == Length && text.All(char.IsAsciiDigit)
            ? new WaybillNumber(text)
            : ShipmentErrors.WaybillInvalid;
    }

    public override string ToString() => Value;
}
