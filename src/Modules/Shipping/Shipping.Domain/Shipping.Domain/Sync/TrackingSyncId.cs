namespace Shipping.Domain.Sync;

/// <summary>Identity of <see cref="TrackingSync"/>; there is one row, <see cref="Single"/>.</summary>
public readonly record struct TrackingSyncId(int Value)
{
    public static TrackingSyncId Single { get; } = new(1);
}
