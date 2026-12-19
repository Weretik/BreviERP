namespace Shipping.Application.Features.Addresses.Commands.SetDefaultDeliveryAddress;

/// <summary>«Зробити основною» (SHP-001 R-02): the address becomes the client's only default one.</summary>
public sealed record SetDefaultDeliveryAddressCommand(Guid Id) : ICommand<Result>;
