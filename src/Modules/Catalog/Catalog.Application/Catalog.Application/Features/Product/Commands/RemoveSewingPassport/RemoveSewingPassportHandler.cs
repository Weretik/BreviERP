using Catalog.Application.Abstractions;
using Catalog.Application.Features.Product.Shared.Passports;
using ProductEntity = Catalog.Domain.Products.Product;

namespace Catalog.Application.Features.Product.Commands.RemoveSewingPassport;

public sealed class RemoveSewingPassportHandler(ICatalogRepository<ProductEntity> repository, TimeProvider timeProvider)
    : ICommandHandler<RemoveSewingPassportCommand, Result<SewingPassportResponse>>
{
    public async ValueTask<Result<SewingPassportResponse>> Handle(RemoveSewingPassportCommand command,
        CancellationToken cancellationToken)
    {
        var product = await repository.FirstOrDefaultAsync(new ProductsForPassportSpec([command.ProductId]), cancellationToken);
        if (product is null) return Result.NotFound();

        var removed = product.RemovePassport(timeProvider.GetUtcNow());
        if (removed.IsFailure) return removed.Error!.ToResult<SewingPassportResponse>();
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(SewingPassportResponse.None(command.ProductId));
    }
}
