using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Queries.GetCustomerAddresses;

/// <summary>Reads the client's addresses without tracking; a client without a book has none.</summary>
public sealed class GetCustomerAddressesHandler(ICustomerLookup customers, IShippingDbContext db)
    : IQueryHandler<GetCustomerAddressesQuery, Result<IReadOnlyList<DeliveryAddressDto>>>
{
    public async ValueTask<Result<IReadOnlyList<DeliveryAddressDto>>> Handle(GetCustomerAddressesQuery query,
        CancellationToken cancellationToken)
    {
        if (await customers.FindIdAsync(query.CustomerId, cancellationToken) is not { } customerId)
            return Result.NotFound(AddressMessages.CustomerNotFound);
        var addresses = await db.AddressBooks.AsNoTracking().Where(x => x.CustomerId == customerId)
            .SelectMany(x => x.Addresses).ToListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<DeliveryAddressDto>>(addresses
            .OrderByDescending(x => x.IsDefault).ThenByDescending(x => x.CreatedAt)
            .Select(DeliveryAddressDto.Of).ToList());
    }
}
