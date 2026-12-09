using Catalog.Application.Features.Product.Queries.GetSewingPassport;
using Catalog.Contracts.Products;
using Mediator;

namespace Catalog.Infrastructure.Contracts.Products;

/// <summary>Model passports for other modules through the Catalog passport query (CAT-020).</summary>
internal sealed class ProductPassportReader(ISender sender) : IProductPassportReader
{
    public async Task<ProductPassport?> GetAsync(int productId, CancellationToken cancellationToken)
    {
        if (productId <= 0) return null;
        var result = await sender.Send(new GetSewingPassportQuery(productId), cancellationToken);
        if (!result.IsSuccess) return null;
        var x = result.Value;
        return x is { MediaFileId: { } fileId, FileName: { } name, PublicUrl: { } url, ContentUrl: { } content }
            ? new ProductPassport(x.ProductId, fileId, name, url, content, x.PageCount)
            : null;
    }
}
