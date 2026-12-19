using Counterparties.Application.Abstractions.Customers.Files;

namespace Counterparties.Application.Features.Customers.Commands.DeleteCustomerFile;

/// <summary>Hides the file through the root first, then removes it from the CDN (CP-003 R-04).</summary>
public sealed class DeleteCustomerFileHandler(
    ICustomerFileStore store,
    ICustomerFileStorage storage,
    TimeProvider clock,
    ILogger<DeleteCustomerFileHandler> logger) : ICommandHandler<DeleteCustomerFileCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteCustomerFileCommand command, CancellationToken cancellationToken)
    {
        Error? refusal = null;
        var removed = await store.ChangeAsync(command.CustomerId, customer =>
        {
            var file = customer.RemoveFile(command.Actor.Author, command.FileId, clock.GetUtcNow());
            refusal = file.Error;
            return file.IsSuccess ? Result.Success(file.Value.StorageKey) : Result.Error();
        }, cancellationToken);
        if (refusal is not null) return refusal.ToResult();
        if (!removed.IsSuccess) return Result.NotFound();

        try
        {
            await storage.DeleteAsync(removed.Value, CancellationToken.None);
        }
        catch (Exception error)
        {
            // The file is already gone from the card; a CDN leftover is harmless.
            logger.LogWarning(error, "CDN file {Key} of a client was not deleted", removed.Value);
        }

        return Result.Success();
    }
}
