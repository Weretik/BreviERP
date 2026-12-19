using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.CreateDeliveryAddress;

/// <summary>«Додати адресу» for a client (SHP-001 R-01, R-02); <paramref name="RequestId"/> is reused on a retry.</summary>
public sealed record CreateDeliveryAddressCommand(Guid CustomerId, AddressInput Input, Guid? RequestId = null)
    : ICommand<Result<DeliveryAddressDto>>;
