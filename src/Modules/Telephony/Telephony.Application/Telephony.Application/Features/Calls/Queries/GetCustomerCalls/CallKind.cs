namespace Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

/// <summary>The filter of the client card tab «Дзвінки» (TEL-001 R-06).</summary>
public enum CallKind
{
    All = 0,
    Incoming = 1,
    Outgoing = 2,
    Missed = 3
}
