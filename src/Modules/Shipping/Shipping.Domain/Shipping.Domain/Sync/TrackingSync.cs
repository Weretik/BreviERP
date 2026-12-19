using BuildingBlocks.Domain.Entity;

namespace Shipping.Domain.Sync;

/// <summary>
/// The last run of «Статуси Нової пошти» (SHP-001 R-07): when it ran, how many waybills it asked about and its error,
/// for «Адміністрування → Нова пошта». One row.
/// </summary>
public sealed class TrackingSync : IAggregateRoot
{
    public const int LastErrorMaxLength = 500;

    private TrackingSync()
    {
    }

    public TrackingSyncId Id { get; private set; }
    public DateTimeOffset? LastRunAt { get; private set; }
    public int LastChecked { get; private set; }
    public int LastChanged { get; private set; }
    public string? LastError { get; private set; }
    public int Version { get; private set; }

    public static TrackingSync Start() => new() { Id = TrackingSyncId.Single };

    public void Finish(DateTimeOffset now, int checkedCount, int changed, string? error)
    {
        LastRunAt = now;
        LastChecked = checkedCount;
        LastChanged = changed;
        var text = string.IsNullOrWhiteSpace(error) ? null : error.Trim();
        LastError = text is { Length: > LastErrorMaxLength } ? text[..LastErrorMaxLength] : text;
        Version++;
    }
}
