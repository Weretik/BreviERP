using Catalog.Application.Abstractions;
using Catalog.Application.Abstractions.Media;
using Catalog.Application.Features.Product.Shared.Passports;
using ProductEntity = Catalog.Domain.Products.Product;

namespace Catalog.Application.Features.Product.Queries.GetSewingPassport;

public sealed class GetSewingPassportHandler(ICatalogReadRepository<ProductEntity> repository, IProductMediaReader media)
    : IQueryHandler<GetSewingPassportQuery, Result<SewingPassportResponse>>
{
    public async ValueTask<Result<SewingPassportResponse>> Handle(GetSewingPassportQuery query,
        CancellationToken cancellationToken)
    {
        var row = await repository.FirstOrDefaultAsync(new ProductPassportRowSpec(query.ProductId), cancellationToken);
        if (row is null) return Result.NotFound();
        if (row.PassportMediaFileId is not { } fileId) return Result.Success(SewingPassportResponse.None(row.ProductId));

        var files = await media.GetFilesAsync([fileId.Value], cancellationToken);
        return Result.Success(SewingPassportResponse.From(row.ProductId, fileId.Value, files));
    }
}
