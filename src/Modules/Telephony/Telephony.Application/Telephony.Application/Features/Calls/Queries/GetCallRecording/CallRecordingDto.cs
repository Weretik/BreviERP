namespace Telephony.Application.Features.Calls.Queries.GetCallRecording;

/// <summary>Binotel's link to the recording; it expires, so the admin plays it at once.</summary>
public sealed record CallRecordingDto(string Url);
