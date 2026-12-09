namespace Catalog.Contracts.Products;

/// <summary>
/// The PDF passport of a sewing model for other modules, such as the print from a production task (CAT-020 R-13).
/// </summary>
public interface IProductPassportReader
{
    /// <summary>Null when the product does not exist, has no passport, or its library file is gone.</summary>
    Task<ProductPassport?> GetAsync(int productId, CancellationToken cancellationToken);
}
