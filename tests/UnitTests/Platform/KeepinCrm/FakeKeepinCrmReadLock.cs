using BuildingBlocks.Application.KeepinCrm;

namespace UnitTests.Platform.KeepinCrm;

/// <summary>The shared KeepinCRM read lock: free, or held by another run when <see cref="HeldElsewhere"/>.</summary>
internal sealed class FakeKeepinCrmReadLock : IKeepinCrmReadLock
{
    public bool HeldElsewhere { get; set; }
    public int Acquired { get; private set; }
    public int Released { get; private set; }

    public Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken)
    {
        if (HeldElsewhere) return Task.FromResult<IAsyncDisposable?>(null);
        Acquired++;
        return Task.FromResult<IAsyncDisposable?>(new Held(this));
    }

    private sealed class Held(FakeKeepinCrmReadLock owner) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            owner.Released++;
            return ValueTask.CompletedTask;
        }
    }
}
