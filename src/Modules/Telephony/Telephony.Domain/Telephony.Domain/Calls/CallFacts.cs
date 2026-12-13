using Telephony.Domain.Calls.Enums;

namespace Telephony.Domain.Calls;

/// <summary>
/// What Binotel says about one finished call, before the rules of <see cref="Call"/> are checked: from the webhook or a
/// call list of the API (TEL-001 R-01).
/// </summary>
public readonly record struct CallFacts(
    long BinotelCallId,
    DateTimeOffset StartedAt,
    CallDirection Direction,
    string? Disposition,
    string? ExternalNumber,
    string? InternalNumber,
    string? EmployeeName,
    int WaitSeconds,
    int TalkSeconds);
