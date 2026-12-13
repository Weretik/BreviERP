namespace Telephony.Application.Abstractions.Binotel;

/// <summary>The link of a call recording, none when Binotel has none, or the reason Binotel could not be read.</summary>
public sealed record BinotelRecordingRead(string? Url, string? Failure)
{
    public bool IsAvailable => Failure is null;

    public static BinotelRecordingRead Unavailable(string reason) => new(null, reason);
}
