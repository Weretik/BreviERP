namespace Telephony.Application.Abstractions.Binotel;

/// <summary>
/// The calls of one window of Binotel's call list, or the Ukrainian reason it could not be read. <paramref name="Skipped"/>
/// holds the reasons of calls that could not be read from the answer.
/// </summary>
public sealed record BinotelCallsRead(IReadOnlyList<CallFacts> Calls, IReadOnlyList<string> Skipped, string? Failure)
{
    public bool IsAvailable => Failure is null;

    public static BinotelCallsRead Unavailable(string reason) => new([], [], reason);
}
