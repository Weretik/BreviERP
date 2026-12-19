namespace Shipping.Application.Features.Tracking.Shared;

/// <summary>How many waybills got an answer, how many changed, and the reason a batch failed, if any.</summary>
public sealed record TrackingOutcome(int Checked, int Changed, string? Failure);
