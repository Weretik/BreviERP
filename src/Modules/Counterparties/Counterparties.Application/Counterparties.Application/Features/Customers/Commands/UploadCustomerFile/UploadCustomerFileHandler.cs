using ActivityLog.Contracts.Actors;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Domain.Customers.Files;

namespace Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;

/// <summary>
/// Uploads the file to the CDN first, outside the client lock, then adds it through the root (CP-003 R-01, R-02). When the
/// root refuses it or saving fails, the uploaded object is removed so no file stays without a row.
/// </summary>
public sealed class UploadCustomerFileHandler(
    ICustomerFileStore store,
    ICustomerFileStorage storage,
    IActivityActorNames names,
    TimeProvider clock) : ICommandHandler<UploadCustomerFileCommand, Result<CustomerFileView>>
{
    public const string DefaultContentType = "application/octet-stream";

    public async ValueTask<Result<CustomerFileView>> Handle(UploadCustomerFileCommand command,
        CancellationToken cancellationToken)
    {
        if (!await store.ExistsAsync(command.CustomerId, cancellationToken)) return Result.NotFound();
        var name = command.DisplayName;
        var contentType = string.IsNullOrWhiteSpace(command.ContentType) ? DefaultContentType : command.ContentType.Trim();
        var key = $"/counterparties/customers/{command.CustomerId:N}/{Guid.NewGuid():N}{SafeExtension(name)}";
        await storage.UploadAsync(command.Content, key, contentType, cancellationToken);

        Error? refusal = null;
        Result<CustomerFile> added;
        try
        {
            added = await store.ChangeAsync(command.CustomerId, customer =>
            {
                var file = customer.AddFile(command.Actor.Author, name, contentType, command.SizeInBytes, key,
                    clock.GetUtcNow());
                refusal = file.Error;
                return file.IsSuccess ? Result.Success(file.Value) : Result.Error();
            }, cancellationToken);
        }
        catch
        {
            await ForgetAsync(key);
            throw;
        }

        if (!added.IsSuccess)
        {
            await ForgetAsync(key);
            return refusal?.ToResult<CustomerFileView>() ?? Result.NotFound();
        }

        var userId = command.Actor.UserId;
        var author = await names.FindAsync(userId, cancellationToken) ?? $"Користувач #{userId}";
        var saved = added.Value;
        return new CustomerFileView(saved.PublicId, saved.Name, saved.ContentType, saved.Bytes, saved.UploadedAt, userId, author);
    }

    private async Task ForgetAsync(string key)
    {
        try { await storage.DeleteAsync(key, CancellationToken.None); }
        catch { /* best effort: a CDN leftover without a row is harmless */ }
    }

    /// <summary>A short Latin extension, so the CDN key stays safe whatever the file is called.</summary>
    private static string SafeExtension(string name)
    {
        var extension = Path.GetExtension(name).ToLowerInvariant();
        return extension.Length is > 1 and <= 8 && extension.Skip(1).All(char.IsAsciiLetterOrDigit) ? extension : "";
    }
}
