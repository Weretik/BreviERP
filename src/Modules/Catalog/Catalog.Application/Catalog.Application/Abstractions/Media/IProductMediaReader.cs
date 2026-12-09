namespace Catalog.Application.Abstractions.Media;

/// <summary>Reads files of the Media module library for product photos and passports, without a database relation.</summary>
public interface IProductMediaReader
{
    /// <summary>Public URLs of the photos that exist; missing ids are left out.</summary>
    Task<IReadOnlyDictionary<int, string>> GetUrlsAsync(IReadOnlyCollection<int> mediaFileIds, CancellationToken cancellationToken);

    /// <summary>The photos that exist with their preview and name; missing ids are left out.</summary>
    Task<IReadOnlyDictionary<int, ProductMediaFile>> GetFilesAsync(IReadOnlyCollection<int> mediaFileIds, CancellationToken cancellationToken);
}
