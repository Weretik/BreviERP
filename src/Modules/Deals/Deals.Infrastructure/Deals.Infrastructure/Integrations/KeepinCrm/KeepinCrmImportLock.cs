using Deals.Application.Abstractions.KeepinCrm;
using Deals.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Deals.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// A session advisory lock on the context's connection, kept open until disposed (database rules 4): the import reads
/// KeepinCRM for minutes before its one save, so a transaction lock would not cover the reading.
/// </summary>
internal sealed class KeepinCrmImportLock(DealsDbContext db) : IKeepinCrmImportLock
{
    public const long LockKey = 681_025_201;

    public async Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken)
    {
        if (!db.Database.IsNpgsql()) return new Held(db, false); // SQLite unit tests run one import at a time.
        await db.Database.OpenConnectionAsync(cancellationToken);
        var locked = await db.Database.SqlQuery<bool>($"SELECT pg_try_advisory_lock({LockKey}) AS \"Value\"")
            .SingleAsync(cancellationToken);
        if (locked) return new Held(db, true);
        await db.Database.CloseConnectionAsync();
        return null;
    }

    private sealed class Held(DealsDbContext db, bool held) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            if (!held) return;
            try
            {
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({LockKey})");
            }
            finally
            {
                // Closing the connection releases a session lock anyway; pooled connections reset it.
                await db.Database.CloseConnectionAsync();
            }
        }
    }
}
