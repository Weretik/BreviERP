namespace Telephony.Application.Features.Lines.Queries.GetInternalLines;

/// <summary>A number seen in calls that no staff member is tied to yet.</summary>
public sealed record UnassignedLineDto(string Number, int CallCount, string? BinotelName);
