using BuildingBlocks.Domain.Identifiers.Products;
using Catalog.Application.Abstractions;
using Catalog.Application.Abstractions.Media;
using Catalog.Application.Features.Product.Shared.Passports;
using ProductEntity = Catalog.Domain.Products.Product;

namespace Catalog.Application.Features.Product.Commands.AttachSewingPassport;

public sealed class AttachSewingPassportHandler(
    ICatalogRepository<ProductEntity> repository,
    IProductMediaReader media,
    TimeProvider timeProvider) : ICommandHandler<AttachSewingPassportCommand, Result<SewingPassportResponse>>
{
    public async ValueTask<Result<SewingPassportResponse>> Handle(AttachSewingPassportCommand command,
        CancellationToken cancellationToken)
    {
        var product = await repository.FirstOrDefaultAsync(new ProductsForPassportSpec([command.ProductId]), cancellationToken);
        if (product is null) return Result.NotFound();

        var files = await media.GetFilesAsync([command.MediaFileId], cancellationToken);
        if (!files.TryGetValue(command.MediaFileId, out var file))
            return Result.Conflict(PassportMessages.FileNotFound(command.MediaFileId));
        if (!file.IsDocument)
            return Result.Invalid(new ValidationError(nameof(command.MediaFileId), PassportMessages.NotADocument));

        var attached = product.AttachPassport(new MediaFileId(command.MediaFileId), timeProvider.GetUtcNow());
        if (attached.IsFailure) return attached.Error!.ToResult<SewingPassportResponse>();
        await repository.SaveChangesAsync(cancellationToken);
        return Result.Success(SewingPassportResponse.From(command.ProductId, command.MediaFileId, files));
    }
}
