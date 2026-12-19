using BuildingBlocks.Application.Idempotency;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.DeleteDeliveryAddress;

/// <summary>
/// Removes the address through its book, which picks the next default (R-02). An address someone already removed answers
/// 204 as well: the result is the same.
/// </summary>
public sealed class DeleteDeliveryAddressHandler(IAddressBookRepository books, IShippingDbContext db, TimeProvider time)
    : ICommandHandler<DeleteDeliveryAddressCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteDeliveryAddressCommand command, CancellationToken cancellationToken)
    {
        var id = new DeliveryAddressId(command.Id);
        var book = await books.FindByAddressAsync(id, cancellationToken);
        if (book is null) return Result.Success();
        var removed = book.Remove(id, time.GetUtcNow());
        if (removed.IsFailure) return removed.Error!.ToResult();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsRace())
        {
            return Result.Conflict(AddressMessages.Concurrent);
        }

        return Result.Success();
    }
}
