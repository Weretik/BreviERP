using Microsoft.EntityFrameworkCore;
using Telephony.Application.Abstractions;
using Telephony.Domain.Lines;

namespace Telephony.Infrastructure.Persistence.Repositories;

/// <summary>Internal number mappings for commands, tracked; the handler saves.</summary>
internal sealed class InternalLineRepository(TelephonyDbContext db) : IInternalLineRepository
{
    public Task<InternalLine?> FindAsync(InternalLineId id, CancellationToken cancellationToken) =>
        db.InternalLines.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> NumberTakenAsync(string number, CancellationToken cancellationToken) =>
        db.InternalLines.AnyAsync(x => x.Number == number, cancellationToken);

    public void Add(InternalLine line) => db.InternalLines.Add(line);

    public void Remove(InternalLine line) => db.InternalLines.Remove(line);
}
