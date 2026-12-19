namespace Shipping.Domain.Addresses;

/// <summary>Identity of <see cref="DeliveryAddress"/>; a version 7 GUID made by the code.</summary>
public readonly record struct DeliveryAddressId(Guid Value)
{
    public static DeliveryAddressId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
