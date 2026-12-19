using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.UpdateDeliveryAddress;

/// <summary>A change of a delivery address (SHP-001 R-01); shipments keep the address they were sent to.</summary>
public sealed record UpdateDeliveryAddressCommand(Guid Id, AddressInput Input) : ICommand<Result<DeliveryAddressDto>>;
