using BuildingBlocks.Application.Idempotency;
using BuildingBlocks.Domain;
using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.CreateDeliveryAddress;

/// <summary>
/// Adds the address to the client's book, making the book on the first address (R-01, R-02). Under a
/// <c>requestId</c> a repeat returns the first address and the same id with other data answers 409 (idempotency rules 2);
/// a copy that loses the race answers the winner. Two people adding the first address at once: the second gets 409.
/// </summary>
public sealed class CreateDeliveryAddressHandler(
    IAddressBookRepository books,
    ICustomerLookup customers,
    IShippingDbContext db,
    TimeProvider time) : ICommandHandler<CreateDeliveryAddressCommand, Result<DeliveryAddressDto>>
{
    public async ValueTask<Result<DeliveryAddressDto>> Handle(CreateDeliveryAddressCommand command,
        CancellationToken cancellationToken)
    {
        var request = RequestKeys.Of(command.RequestId, command with { RequestId = null });
        if (await SavedAsync(request, cancellationToken) is { } saved) return saved;

        var customer = await customers.FindActiveAsync(command.CustomerId, cancellationToken);
        if (customer is null) return Result.NotFound(AddressMessages.CustomerNotFound);
        var content = command.Input.ToContent();
        if (content.IsFailure) return content.Error!.ToResult<DeliveryAddressDto>();

        var now = time.GetUtcNow();
        var book = await books.FindByCustomerAsync(customer.Id, cancellationToken);
        if (book is null)
        {
            book = AddressBook.Create(customer.Id, now);
            books.Add(book);
        }

        var added = book.Add(content.Value, request, now);
        if (added.IsFailure) return added.Error!.ToResult<DeliveryAddressDto>();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            books.Forget(book);
            if (await SavedAsync(request, cancellationToken) is { } other) return other;
            return Result.Conflict(AddressMessages.Concurrent);
        }

        return Result.Created(DeliveryAddressDto.Of(added.Value));
    }

    private async Task<Result<DeliveryAddressDto>?> SavedAsync(RequestKey? request, CancellationToken cancellationToken)
    {
        if (request is not { } key) return null;
        var saved = await db.AddressBooks.AsNoTracking().SelectMany(x => x.Addresses)
            .Where(x => x.RequestId == key.Id).SingleOrDefaultAsync(cancellationToken);
        if (saved is null) return null;
        return key.Matches(saved.RequestHash)
            ? Result.Success(DeliveryAddressDto.Of(saved))
            : RequestKeys.Conflict<DeliveryAddressDto>();
    }
}
