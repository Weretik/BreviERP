namespace Shipping.Domain.Addresses.Content;

/// <summary>Where Nova Poshta delivers (SHP-001 R-01): a branch, a parcel locker or a courier to a street address.</summary>
public enum DeliveryKind
{
    Branch = 1,
    Postomat = 2,
    Courier = 3
}
