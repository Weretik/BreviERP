namespace Telephony.Application.Features.Calls.Commands.RecordBinotelCall;

/// <summary><paramref name="Added"/> is false for a call that was already saved (a repeat or the task was first).</summary>
public sealed record RecordBinotelCallResponse(bool Added);
