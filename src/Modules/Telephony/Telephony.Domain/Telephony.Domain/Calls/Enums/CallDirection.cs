namespace Telephony.Domain.Calls.Enums;

/// <summary>Who started a call: Binotel <c>callType</c> 0 is incoming, 1 outgoing (TEL-001 R-01).</summary>
public enum CallDirection
{
    Incoming = 0,
    Outgoing = 1
}
