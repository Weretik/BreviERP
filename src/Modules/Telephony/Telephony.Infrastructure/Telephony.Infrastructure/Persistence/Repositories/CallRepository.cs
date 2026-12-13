using Microsoft.EntityFrameworkCore;
using Telephony.Application.Abstractions;
using Telephony.Domain.Calls;
using Telephony.Domain.Calls.ValueObjects;

namespace Telephony.Infrastructure.Persistence.Repositories;

/// <summary>Calls for commands, tracked; the handler saves.</summary>
internal sealed class CallRepository(TelephonyDbContext db) : ICallRepository
{
    public async Task<IReadOnlyList<Call>> ListByBinotelIdsAsync(IReadOnlyCollection<BinotelCallId> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return [];
        var wanted = ids.Distinct().ToList();
        return await db.Calls.Where(x => wanted.Contains(x.BinotelCallId)).ToListAsync(cancellationToken);
    }

    public void Add(Call call) => db.Calls.Add(call);
}
