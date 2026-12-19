using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Shipping.Application.Abstractions;
using Shipping.Domain.Addresses;

namespace Shipping.Infrastructure.Persistence.Repositories;

/// <summary>Address books with their addresses, tracked; the handler saves.</summary>
internal sealed class AddressBookRepository(ShippingDbContext db) : IAddressBookRepository
{
    public Task<AddressBook?> FindByCustomerAsync(CustomerId customerId, CancellationToken cancellationToken) =>
        db.AddressBooks.Include(x => x.Addresses).SingleOrDefaultAsync(x => x.CustomerId == customerId, cancellationToken);

    public Task<AddressBook?> FindByAddressAsync(DeliveryAddressId addressId, CancellationToken cancellationToken) =>
        db.AddressBooks.Include(x => x.Addresses)
            .SingleOrDefaultAsync(x => x.Addresses.Any(a => a.Id == addressId), cancellationToken);

    public void Add(AddressBook book) => db.AddressBooks.Add(book);

    public void Forget(AddressBook book)
    {
        foreach (var address in book.Addresses) db.Entry(address).State = EntityState.Detached;
        db.Entry(book).State = EntityState.Detached;
    }
}
