namespace Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;

/// <summary>What one step did. <paramref name="Connected"/> is false without key and secret, and then nothing ran.</summary>
/// <param name="CaughtUp">The recent period reaches the time of the step.</param>
/// <param name="HistoryReachedAt">The history is loaded back to this time.</param>
public sealed record SyncBinotelCallsResponse(
    bool Connected,
    int Windows,
    int Received,
    int Added,
    int Updated,
    IReadOnlyList<string> Skipped,
    bool CaughtUp,
    bool HistoryComplete,
    DateTimeOffset? HistoryReachedAt)
{
    public static SyncBinotelCallsResponse NotConnected { get; } = new(false, 0, 0, 0, 0, [], true, true, null);
}
