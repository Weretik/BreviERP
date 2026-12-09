using Production.Application.Abstractions;
using Production.Application.Features.Files.Shared;

namespace Production.Application.Features.Files.Queries.GetProductionFileContent;

public sealed class GetProductionFileContentHandler(IProductionDbContext db, IProductionFileStorage storage)
    : IQueryHandler<GetProductionFileContentQuery, Result<ProductionFileContent>>
{
    public async ValueTask<Result<ProductionFileContent>> Handle(GetProductionFileContentQuery query,
        CancellationToken cancellationToken)
    {
        var file = await db.OrderFiles
            .Where(x => x.Id == query.Id && x.DeletedAt == null && x.StorageKey != null)
            .Join(db.Orders.AsNoTracking().Where(x => x.DeletedAt == null), x => x.OrderId, x => x.Id,
                (file, _) => new { file.Url, file.ContentType, file.Name })
            .FirstOrDefaultAsync(cancellationToken);
        if (file is null || !ProductionFileTypes.IsViewable(file.ContentType))
            return Result<ProductionFileContent>.NotFound(FileMessages.NotFound);

        var content = await storage.DownloadAsync(file.Url, cancellationToken);
        return Result.Success(new ProductionFileContent(content, file.ContentType, file.Name));
    }
}
