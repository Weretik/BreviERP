using BuildingBlocks.Application.KeepinCrm;
using Npgsql;

namespace BuildingBlocks.Infrastructure.KeepinCrm;

/// <summary>
/// A session advisory lock (key <see cref="LockKey"/>) on its own connection, kept open until disposed (database rules
/// 4): a run reads KeepinCRM for minutes before its one save, so a transaction lock would not cover the reading. One key
/// for every KeepinCRM import and sync, so across modules and Cloud Run instances one run reads at a time.
/// </summary>
public sealed class KeepinCrmReadLock(string connectionString) : IKeepinCrmReadLock
{
    /// <summary>The key the deal import used alone (DEAL-001); since TSK-002 every KeepinCRM reader shares it.</summary>
    public const long LockKey = 681_025_201;

    public async Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken)
    {
        var connection = new NpgsqlConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand($"SELECT pg_try_advisory_lock({LockKey})", connection);
            if (await command.ExecuteScalarAsync(cancellationToken) is true) return new Held(connection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }

        await connection.DisposeAsync();
        return null;
    }

    private sealed class Held(NpgsqlConnection connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                await using var command = new NpgsqlCommand($"SELECT pg_advisory_unlock({LockKey})", connection);
                await command.ExecuteNonQueryAsync();
            }
            finally
            {
                // Closing the connection releases a session lock anyway; pooled connections reset it.
                await connection.DisposeAsync();
            }
        }
    }
}
