namespace Telephony.Domain.Calls.ValueObjects;

/// <summary>
/// Binotel's <c>generalCallID</c>: the stable key of a call in Binotel, unique among calls (TEL-001 R-02). A call checks
/// that it is positive before it is recorded.
/// </summary>
public readonly record struct BinotelCallId(long Value)
{
    public bool IsValid => Value > 0;

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
