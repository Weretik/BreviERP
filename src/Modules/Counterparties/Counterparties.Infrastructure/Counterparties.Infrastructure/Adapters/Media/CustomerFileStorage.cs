using Counterparties.Application.Abstractions.Customers.Files;
using Media.Contracts.Storage;

namespace Counterparties.Infrastructure.Adapters.Media;

/// <summary>Client files go to the same CDN as production task files, in their own folder (CP-003 R-02).</summary>
internal sealed class CustomerFileStorage(ICdnStorage storage) : ICustomerFileStorage
{
    public Task UploadAsync(Stream content, string storageKey, string contentType, CancellationToken cancellationToken) =>
        storage.UploadAsync(content, storageKey, contentType, cancellationToken);

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken) =>
        storage.DeleteAsync(storageKey, cancellationToken);

    public Task<byte[]> DownloadAsync(string storageKey, CancellationToken cancellationToken) =>
        storage.PublicUrl(storageKey) is { } url
            ? storage.DownloadAsync(url, cancellationToken)
            : throw new InvalidOperationException("The Brevi CDN is not configured on this server.");

    public string? PublicUrl(string storageKey) => storage.PublicUrl(storageKey);
}
