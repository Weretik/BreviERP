using BuildingBlocks.Domain.Identifiers.People;

namespace Shipping.Application.Abstractions;

/// <summary>Address books for commands, tracked with their addresses; the handler saves.</summary>
public interface IAddressBookRepository
{
    Task<AddressBook?> FindByCustomerAsync(CustomerId customerId, CancellationToken cancellationToken);

    Task<AddressBook?> FindByAddressAsync(DeliveryAddressId addressId, CancellationToken cancellationToken);

    void Add(AddressBook book);

    /// <summary>Stops tracking a book whose save lost a race, so the context can read the winner.</summary>
    void Forget(AddressBook book);
}
