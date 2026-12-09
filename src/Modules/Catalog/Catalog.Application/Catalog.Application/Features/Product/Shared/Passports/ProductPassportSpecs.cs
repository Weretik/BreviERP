using BuildingBlocks.Domain.Identifiers.Products;
using Catalog.Domain.Products.Enums;
using ProductEntity = Catalog.Domain.Products.Product;

namespace Catalog.Application.Features.Product.Shared.Passports;

/// <summary>Products to change their passport, tracked; deleted ones are left out.</summary>
public sealed class ProductsForPassportSpec : Specification<ProductEntity>
{
    public ProductsForPassportSpec(IReadOnlyCollection<int> ids)
    {
        var keys = ids.Distinct().Select(x => new ProductId(x)).ToList();
        Query.Where(x => keys.Contains(x.Id) && !x.IsDeleted);
    }
}

/// <summary>The passport reference of one product, read without tracking.</summary>
public sealed class ProductPassportRowSpec : Specification<ProductEntity, ProductPassportRow>
{
    public ProductPassportRowSpec(int id)
    {
        var key = new ProductId(id);
        Query.AsNoTracking().Where(x => x.Id == key && !x.IsDeleted)
            .Select(x => new ProductPassportRow(x.Id.Value, x.Type, x.PassportMediaFileId));
    }
}

public sealed record ProductPassportRow(int ProductId, ProductType Type, MediaFileId? PassportMediaFileId);

/// <summary>
/// Sewing models that sell under any of <paramref name="skus"/> (a variant's site article), with those SKUs and the
/// current passport: one query for the whole auto-link request (CAT-020 R-09).
/// </summary>
public sealed class SewingModelsBySkuSpec : Specification<ProductEntity, SewingModelSkuRow>
{
    public SewingModelsBySkuSpec(IReadOnlyCollection<string> skus)
    {
        var keys = skus.Distinct().ToList();
        Query.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Type == ProductType.Sewing && x.Articles.Any(a => keys.Contains(a.SaleSku)))
            .Select(x => new SewingModelSkuRow(x.Id.Value, x.ModelCode, x.Name, x.PassportMediaFileId,
                x.Articles.Where(a => keys.Contains(a.SaleSku)).Select(a => a.SaleSku).ToList()));
    }
}

public sealed record SewingModelSkuRow(int ProductId, string? ModelCode, string Name, MediaFileId? PassportMediaFileId,
    List<string> Skus);
