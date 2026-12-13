namespace Telephony.Application.Features.Lines.Queries.GetInternalLines;

/// <summary>
/// Two reads without tracking: the mappings, and per internal number of the calls its count and the employee name of
/// its latest call (grouped in SQL on the InternalNumber index).
/// </summary>
public sealed class GetInternalLinesHandler(ITelephonyDbContext db) : IQueryHandler<GetInternalLinesQuery, InternalLinesDto>
{
    public async ValueTask<InternalLinesDto> Handle(GetInternalLinesQuery query, CancellationToken cancellationToken)
    {
        var lines = await db.InternalLines.AsNoTracking().OrderBy(x => x.Number)
            .Select(x => new { x.Id, x.Number, x.StaffUserId, x.StaffName })
            .ToListAsync(cancellationToken);
        var seen = await db.Calls.AsNoTracking().Where(x => x.InternalNumber != null)
            .GroupBy(x => x.InternalNumber!)
            .Select(g => new
            {
                Number = g.Key,
                Count = g.Count(),
                Name = g.OrderByDescending(x => x.StartedAt).Select(x => x.EmployeeName).FirstOrDefault()
            })
            .ToListAsync(cancellationToken);
        var byNumber = seen.ToDictionary(x => x.Number, StringComparer.Ordinal);

        var mapped = lines.Select(x => new InternalLineDto(x.Id.Value, x.Number, x.StaffUserId.Value, x.StaffName,
            byNumber.GetValueOrDefault(x.Number)?.Count ?? 0, byNumber.GetValueOrDefault(x.Number)?.Name)).ToArray();
        var taken = lines.Select(x => x.Number).ToHashSet(StringComparer.Ordinal);
        var unassigned = seen.Where(x => !taken.Contains(x.Number))
            .OrderByDescending(x => x.Count).ThenBy(x => x.Number, StringComparer.Ordinal)
            .Select(x => new UnassignedLineDto(x.Number, x.Count, x.Name)).ToArray();
        return new InternalLinesDto(mapped, unassigned);
    }
}
