namespace Shipping.Application.Features.Tracking.Queries.GetShippingStatus;

/// <summary>
/// Whether the key is set, the last run of «Статуси Нової пошти» and how many shipments it follows now. Never the key.
/// </summary>
public sealed record ShippingStatusDto(
    bool Connected,
    DateTimeOffset? LastRunAt,
    int LastChecked,
    int LastChanged,
    string? LastError,
    int Tracked,
    int Total);
