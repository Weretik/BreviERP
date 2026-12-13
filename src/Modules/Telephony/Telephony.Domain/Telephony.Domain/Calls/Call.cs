using BuildingBlocks.Domain.Entity;
using Telephony.Domain.Calls.Enums;
using Telephony.Domain.Calls.ValueObjects;

namespace Telephony.Domain.Calls;

/// <summary>
/// One finished phone call of Binotel (TEL-001): who called whom, when, how it ended and how long it lasted. It is read
/// only in Brevi and changes only by newer facts from Binotel (webhook or call list). It keeps no client: the client
/// card finds its calls by the match key of the outside number (D2).
/// </summary>
public sealed class Call : IAggregateRoot
{
    public const int DispositionMaxLength = 30;
    public const int InternalNumberMaxLength = 20;
    public const int EmployeeNameMaxLength = 200;

    private Call()
    {
        Disposition = string.Empty;
        ExternalNumber = string.Empty;
        ExternalKey = string.Empty;
    }

    private Call(CallId id, BinotelCallId binotelCallId, DateTimeOffset now)
    {
        Id = id;
        BinotelCallId = binotelCallId;
        Disposition = string.Empty;
        ExternalNumber = string.Empty;
        ExternalKey = string.Empty;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public CallId Id { get; private set; }
    public BinotelCallId BinotelCallId { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public CallDirection Direction { get; private set; }
    public CallOutcome Outcome { get; private set; }

    /// <summary>Binotel's disposition code as it came (ANSWER, NOANSWER…); <see cref="Outcome"/> groups it.</summary>
    public string Disposition { get; private set; }

    /// <summary>The outside number as Binotel sent it.</summary>
    public string ExternalNumber { get; private set; }

    /// <summary>The match key of <see cref="ExternalNumber"/>: its last 9 digits (<see cref="ExternalPhone"/>, D2).</summary>
    public string ExternalKey { get; private set; }

    /// <summary>The internal line that took or made the call; a group number when nobody answered.</summary>
    public string? InternalNumber { get; private set; }

    /// <summary>The employee name Binotel sent with the call.</summary>
    public string? EmployeeName { get; private set; }

    public int WaitSeconds { get; private set; }
    public int TalkSeconds { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Concurrency token: every change adds one.</summary>
    public int Version { get; private set; }

    /// <summary>Incoming and not answered (R-01).</summary>
    public bool IsMissed => IsMissedCall(Direction, Outcome);

    /// <summary>Binotel keeps a recording of an answered call that lasted (R-01).</summary>
    public bool HasRecording => HasRecordingOf(Outcome, TalkSeconds);

    public static bool IsMissedCall(CallDirection direction, CallOutcome outcome) =>
        direction == CallDirection.Incoming && outcome != CallOutcome.Answered;

    public static bool HasRecordingOf(CallOutcome outcome, int talkSeconds) =>
        outcome == CallOutcome.Answered && talkSeconds > 0;

    /// <summary>A new call from Binotel's facts; every rule of R-01 is checked first.</summary>
    public static DomainResult<Call> Record(CallFacts facts, DateTimeOffset now)
    {
        var binotelId = new BinotelCallId(facts.BinotelCallId);
        if (!binotelId.IsValid) return CallErrors.BinotelIdInvalid;
        var checkedFacts = Check(facts);
        if (checkedFacts.IsFailure) return checkedFacts.Error!;

        var call = new Call(CallId.New(now), binotelId, now);
        call.Apply(checkedFacts.Value);
        return call;
    }

    /// <summary>Takes newer facts of the same call; false when nothing differed and nothing changed (R-02).</summary>
    public DomainResult<bool> Refresh(CallFacts facts, DateTimeOffset now)
    {
        if (facts.BinotelCallId != BinotelCallId.Value) return CallErrors.BinotelIdInvalid;
        var checkedFacts = Check(facts);
        if (checkedFacts.IsFailure) return checkedFacts.Error!;
        if (Same(checkedFacts.Value)) return false;

        Apply(checkedFacts.Value);
        UpdatedAt = now;
        Version++;
        return true;
    }

    private static DomainResult<CheckedFacts> Check(CallFacts facts)
    {
        if (facts.StartedAt == default) return CallErrors.StartRequired;
        if (!Enum.IsDefined(facts.Direction)) return CallErrors.DirectionInvalid;
        if (facts.WaitSeconds < 0 || facts.TalkSeconds < 0) return CallErrors.SecondsNegative;
        var phone = ExternalPhone.Create(facts.ExternalNumber);
        if (phone.IsFailure) return phone.Error!;
        var internalNumber = Clean(facts.InternalNumber);
        if (internalNumber is { Length: > InternalNumberMaxLength }) return CallErrors.InternalNumberTooLong;

        var disposition = Cut(Clean(facts.Disposition)?.ToUpperInvariant() ?? string.Empty, DispositionMaxLength);
        var employee = Clean(facts.EmployeeName) is { } name ? Cut(name, EmployeeNameMaxLength) : null;
        return new CheckedFacts(facts.StartedAt.ToUniversalTime(), facts.Direction, disposition,
            CallOutcomes.FromDisposition(disposition), phone.Value, internalNumber, employee, facts.WaitSeconds,
            facts.TalkSeconds);
    }

    private void Apply(CheckedFacts facts)
    {
        StartedAt = facts.StartedAt;
        Direction = facts.Direction;
        Disposition = facts.Disposition;
        Outcome = facts.Outcome;
        ExternalNumber = facts.Phone.Number;
        ExternalKey = facts.Phone.Key;
        InternalNumber = facts.InternalNumber;
        EmployeeName = facts.EmployeeName;
        WaitSeconds = facts.WaitSeconds;
        TalkSeconds = facts.TalkSeconds;
    }

    private bool Same(CheckedFacts facts) =>
        StartedAt == facts.StartedAt && Direction == facts.Direction && Disposition == facts.Disposition
        && ExternalNumber == facts.Phone.Number && InternalNumber == facts.InternalNumber
        && EmployeeName == facts.EmployeeName && WaitSeconds == facts.WaitSeconds && TalkSeconds == facts.TalkSeconds;

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string Cut(string value, int length) => value.Length <= length ? value : value[..length];

    private readonly record struct CheckedFacts(
        DateTimeOffset StartedAt,
        CallDirection Direction,
        string Disposition,
        CallOutcome Outcome,
        ExternalPhone Phone,
        string? InternalNumber,
        string? EmployeeName,
        int WaitSeconds,
        int TalkSeconds);
}
