namespace Production.Application.Features.Orders.Commands.ConfirmProductionShipment;

/// <summary>The real pieces and day of an old «Фактично відвантажено»; <paramref name="Version"/> guards the card.</summary>
public sealed record ConfirmProductionShipmentInput(int Version, int Quantity, DateOnly ShippedOn, string? Comment);
