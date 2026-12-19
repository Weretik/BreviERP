namespace Shipping.Application.Features.Addresses.Commands.DeleteDeliveryAddress;

/// <summary>Removes a delivery address (SHP-001 R-02); shipments sent to it keep their copy of it.</summary>
public sealed record DeleteDeliveryAddressCommand(Guid Id) : ICommand<Result>;
