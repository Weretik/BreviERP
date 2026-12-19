using BuildingBlocks.Application.Idempotency;
using Shipping.Application.Features.Addresses.Shared;

namespace Shipping.Application.Features.Addresses.Commands.UpdateDeliveryAddress;

/// <summary>Changes the address through its book; a change that differs in nothing saves nothing.</summary>
public sealed class UpdateDeliveryAddressHandler(IAddressBookRepository books, IShippingDbContext db, TimeProvider time)
    : ICommandHandler<UpdateDeliveryAddressCommand, Result<DeliveryAddressDto>>
{
    public async ValueTask<Result<DeliveryAddressDto>> Handle(UpdateDeliveryAddressCommand command,
        CancellationToken cancellationToken)
    {
        var id = new DeliveryAddressId(command.Id);
        var book = await books.FindByAddressAsync(id, cancellationToken);
        if (book is null) return AddressBookErrors.NotFound.ToResult<DeliveryAddressDto>();
        var content = command.Input.ToContent();
        if (content.IsFailure) return content.Error!.ToResult<DeliveryAddressDto>();

        var changed = book.Change(id, content.Value, time.GetUtcNow());
        if (changed.IsFailure) return changed.Error!.ToResult<DeliveryAddressDto>();
        if (changed.Value)
        {
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsRace())
            {
                return Result.Conflict(AddressMessages.Concurrent);
            }
        }

        return Result.Success(DeliveryAddressDto.Of(book.Find(id)!));
    }
}
