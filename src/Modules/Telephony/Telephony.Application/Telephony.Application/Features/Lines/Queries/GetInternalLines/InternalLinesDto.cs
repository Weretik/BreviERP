namespace Telephony.Application.Features.Lines.Queries.GetInternalLines;

public sealed record InternalLinesDto(IReadOnlyList<InternalLineDto> Lines, IReadOnlyList<UnassignedLineDto> Unassigned);
