namespace Correspondence.Application.Abstractions.Gmail;

/// <summary>How a request to Gmail ended (MAIL-001 R-13).</summary>
public enum GmailOutcome
{
    Ok = 0,

    /// <summary>The letter or file is no longer in the mailbox.</summary>
    Missing = 1,

    /// <summary>The letter came but could not be understood.</summary>
    Unreadable = 2,

    /// <summary>Gmail did not answer or refused for now.</summary>
    Unavailable = 3,

    /// <summary>The consent was withdrawn or expired.</summary>
    AccessLost = 4
}

/// <summary>A value from Gmail, or why there is none in Ukrainian, without tokens or letter content.</summary>
public sealed record GmailRead<T>(GmailOutcome Outcome, T? Value, string? Reason)
{
    public bool IsOk => Outcome == GmailOutcome.Ok;
}

public static class GmailRead
{
    public static GmailRead<T> Ok<T>(T value) => new(GmailOutcome.Ok, value, null);

    public static GmailRead<T> Failed<T>(GmailOutcome outcome, string reason) => new(outcome, default, reason);
}
