namespace Shipping.Application.Abstractions;

/// <summary>The one row of the status task, tracked; the handler saves.</summary>
public interface ITrackingSyncRepository
{
    Task<TrackingSync?> GetAsync(CancellationToken cancellationToken);

    void Add(TrackingSync sync);
}
