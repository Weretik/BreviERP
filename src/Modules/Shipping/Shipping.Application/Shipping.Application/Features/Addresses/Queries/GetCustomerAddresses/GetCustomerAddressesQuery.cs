using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Queries.GetCustomerAddresses;

/// <summary>The delivery addresses of a client, the default first, then the newest (SHP-001 R-06).</summary>
public sealed record GetCustomerAddressesQuery(Guid CustomerId) : IQuery<Result<IReadOnlyList<DeliveryAddressDto>>>;
