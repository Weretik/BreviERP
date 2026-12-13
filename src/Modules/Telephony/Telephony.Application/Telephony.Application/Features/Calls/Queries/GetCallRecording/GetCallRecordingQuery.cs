namespace Telephony.Application.Features.Calls.Queries.GetCallRecording;

/// <summary>A fresh link to the recording of a call, asked from Binotel when «Слухати» is pressed (TEL-001 D5, R-08).</summary>
public sealed record GetCallRecordingQuery(Guid CallId) : IQuery<Result<CallRecordingDto>>;
