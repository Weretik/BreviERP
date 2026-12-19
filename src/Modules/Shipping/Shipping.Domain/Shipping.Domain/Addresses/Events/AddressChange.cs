namespace Shipping.Domain.Addresses.Events;

/// <summary>What a person did to a delivery address, for «Журнал дій».</summary>
public enum AddressChange
{
    Added = 1,
    Changed = 2,
    MadeDefault = 3,
    Removed = 4
}
