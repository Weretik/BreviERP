namespace Telephony.Application.Features.Lines.Queries.GetInternalLines;

/// <summary>The internal number mappings and the numbers seen in calls without one (TEL-001 R-09).</summary>
public sealed record GetInternalLinesQuery : IQuery<InternalLinesDto>;
