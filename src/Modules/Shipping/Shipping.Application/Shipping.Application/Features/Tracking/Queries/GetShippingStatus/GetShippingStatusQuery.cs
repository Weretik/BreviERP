namespace Shipping.Application.Features.Tracking.Queries.GetShippingStatus;

/// <summary>«Адміністрування → Нова пошта» (SHP-001 R-08).</summary>
public sealed record GetShippingStatusQuery : IQuery<Result<ShippingStatusDto>>;
