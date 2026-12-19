namespace Shipping.Domain.Addresses;

/// <summary>Identity of <see cref="AddressBook"/>; a version 7 GUID made by the code.</summary>
public readonly record struct AddressBookId(Guid Value)
{
    public static AddressBookId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));
}
