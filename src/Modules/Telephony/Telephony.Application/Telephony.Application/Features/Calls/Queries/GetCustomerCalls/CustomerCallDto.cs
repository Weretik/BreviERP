namespace Telephony.Application.Features.Calls.Queries.GetCustomerCalls;

/// <summary>A row of the client card tab «Дзвінки».</summary>
/// <param name="Direction">«incoming» or «outgoing».</param>
/// <param name="Outcome">«answered», «noAnswer», «busy», «failed», «voicemail» or «other» (R-01).</param>
/// <param name="ManagerName">The staff member of the internal number, else Binotel's employee name (R-07).</param>
/// <param name="TalkSeconds">Length of the talk; 0 when nobody answered.</param>
public sealed record CustomerCallDto(
    Guid Id,
    DateTimeOffset StartedAt,
    string Direction,
    bool Missed,
    string Outcome,
    string ExternalNumber,
    string? InternalNumber,
    string? ManagerName,
    int WaitSeconds,
    int TalkSeconds,
    bool HasRecording);
