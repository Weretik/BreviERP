namespace Shipping.Domain.Shipments.Tracking;

/// <summary>
/// Nova Poshta's many status codes in the groups a manager needs (SHP-001 R-05). <see cref="Received"/>,
/// <see cref="Returned"/> and <see cref="Deleted"/> are final: such a waybill is not asked about again.
/// </summary>
public enum TrackingState
{
    /// <summary>Not asked yet, or Nova Poshta is not connected.</summary>
    NotChecked = 0,
    Created = 1,
    InTransit = 2,
    AtBranch = 3,
    Received = 4,
    Returned = 5,
    Deleted = 6,
    NotFound = 7,
    Other = 8
}
