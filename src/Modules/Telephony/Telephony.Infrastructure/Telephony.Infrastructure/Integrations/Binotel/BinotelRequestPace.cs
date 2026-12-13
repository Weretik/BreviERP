namespace Telephony.Infrastructure.Integrations.Binotel;

/// <summary>
/// Keeps Binotel requests of this process at most <see cref="BinotelOptions.RequestsPerMinute"/> a minute across steps
/// and requests (R-05). A singleton: one task run sends many steps, each in its own scope.
/// </summary>
internal sealed class BinotelRequestPace(TimeProvider time)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset? _last;

    public async Task WaitAsync(int requestsPerMinute, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (requestsPerMinute > 0 && _last is { } last)
            {
                var due = last + TimeSpan.FromMinutes(1.0 / requestsPerMinute);
                var wait = due - time.GetUtcNow();
                if (wait > TimeSpan.Zero) await Task.Delay(wait, time, cancellationToken);
            }

            _last = time.GetUtcNow();
        }
        finally
        {
            _gate.Release();
        }
    }
}
