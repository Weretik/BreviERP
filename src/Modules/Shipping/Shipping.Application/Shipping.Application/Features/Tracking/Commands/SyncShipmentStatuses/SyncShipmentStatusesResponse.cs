namespace Shipping.Application.Features.Tracking.Commands.SyncShipmentStatuses;

/// <summary>What the run did. <paramref name="Connected"/> is false without the API key, and then nothing ran.</summary>
public sealed record SyncShipmentStatusesResponse(bool Connected, int Tracked, int Checked, int Changed)
{
    public static SyncShipmentStatusesResponse NotConnected { get; } = new(false, 0, 0, 0);
}
