namespace Correspondence.Infrastructure.Integrations.Gmail;

/// <summary>
/// Spreads full letter reads of this process evenly, below Google's limit (MAIL-001 R-14). A singleton: one task run
/// sends many steps, each in its own scope.
/// </summary>
internal sealed class GmailPace(TimeProvider time)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTimeOffset _next = DateTimeOffset.MinValue;

    public async Task WaitAsync(int perMinute, CancellationToken cancellationToken)
    {
        if (perMinute <= 0) return;
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var wait = _next - time.GetUtcNow();
            if (wait > TimeSpan.Zero) await Task.Delay(wait, time, cancellationToken);
            _next = time.GetUtcNow() + TimeSpan.FromMinutes(1.0 / perMinute);
        }
        finally
        {
            _gate.Release();
        }
    }
}
