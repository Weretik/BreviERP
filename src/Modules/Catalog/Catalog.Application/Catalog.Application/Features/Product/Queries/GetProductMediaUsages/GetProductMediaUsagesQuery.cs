namespace Catalog.Application.Features.Product.Queries.GetProductMediaUsages;

/// <summary>
/// Products whose photos or passport (CAT-020) use the given Media library files; the Media module asks before deleting
/// a file.
/// </summary>
public sealed record GetProductMediaUsagesQuery(IReadOnlyCollection<int> MediaFileIds)
    : IQuery<Result<IReadOnlyList<ProductMediaUsage>>>;

/// <param name="IsPassport">The file is the model's PDF passport, not a photo.</param>
public sealed record ProductMediaUsage(int MediaFileId, int ProductId, string ProductName, bool IsPassport = false);
