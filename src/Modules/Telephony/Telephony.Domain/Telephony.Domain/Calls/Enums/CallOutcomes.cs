namespace Telephony.Domain.Calls.Enums;

/// <summary>The outcome table of TEL-001 R-01: Binotel's disposition codes grouped into what a manager reads.</summary>
public static class CallOutcomes
{
    public static CallOutcome FromDisposition(string disposition) => disposition.Trim().ToUpperInvariant() switch
    {
        "ANSWER" or "TRANSFER" => CallOutcome.Answered,
        "NOANSWER" or "CANCEL" => CallOutcome.NoAnswer,
        "BUSY" => CallOutcome.Busy,
        "CONGESTION" or "CHANUNAVAIL" or "FAILED" => CallOutcome.Failed,
        "VM" or "VM-SUCCESS" => CallOutcome.Voicemail,
        _ => CallOutcome.Other
    };
}
