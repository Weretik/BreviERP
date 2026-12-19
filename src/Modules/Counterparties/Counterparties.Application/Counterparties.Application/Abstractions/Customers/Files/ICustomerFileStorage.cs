namespace Counterparties.Application.Abstractions.Customers.Files;

/// <summary>Stores client files on the Brevi CDN (CP-003); implemented in Infrastructure over Media's storage.</summary>
public interface ICustomerFileStorage
{
    Task UploadAsync(Stream content, string storageKey, string contentType, CancellationToken cancellationToken);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);

    Task<byte[]> DownloadAsync(string storageKey, CancellationToken cancellationToken);

    /// <summary>The CDN address of a stored file; null when the CDN is not configured.</summary>
    string? PublicUrl(string storageKey);
}
