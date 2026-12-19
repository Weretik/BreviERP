using BuildingBlocks.Application.Idempotency;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.SetDefaultDeliveryAddress;

/// <summary>Makes the address the default through its book; a repeat saves nothing.</summary>
public sealed class SetDefaultDeliveryAddressHandler(IAddressBookRepository books, IShippingDbContext db, TimeProvider time)
    : ICommandHandler<SetDefaultDeliveryAddressCommand, Result>
{
    public async ValueTask<Result> Handle(SetDefaultDeliveryAddressCommand command, CancellationToken cancellationToken)
    {
        var id = new DeliveryAddressId(command.Id);
        var book = await books.FindByAddressAsync(id, cancellationToken);
        if (book is null) return AddressBookErrors.NotFound.ToResult();
        var made = book.MakeDefault(id, time.GetUtcNow());
        if (made.IsFailure) return made.Error!.ToResult();
        if (!made.Value) return Result.Success();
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
