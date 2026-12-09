using Production.Application.Abstractions;
using Production.Application.Features.Files.Shared;

namespace Production.Application.Features.Files.Queries.GetProductionFiles;

public sealed class GetProductionFilesHandler(IProductionDbContext db)
    : IQueryHandler<GetProductionFilesQuery, Result<ProductionFilesPageResponse>>
{
    public async ValueTask<Result<ProductionFilesPageResponse>> Handle(GetProductionFilesQuery query,
        CancellationToken cancellationToken)
    {
        var files = db.OrderFiles.Where(x => x.DeletedAt == null);
        if (query.Type == ProductionFileTypes.Image)
            files = files.Where(x => x.ContentType.StartsWith(ProductionFileTypes.ImagePrefix));
        else if (query.Type == ProductionFileTypes.Document)
            files = files.Where(x => !x.ContentType.StartsWith(ProductionFileTypes.ImagePrefix));

        var rows = files.Join(db.Orders.AsNoTracking().Where(x => x.DeletedAt == null), x => x.OrderId, x => x.Id,
            (file, order) => new { File = file, Order = order });
        foreach (var (pattern, number) in ProductionFileSearch.Words(query.Search))
        {
            rows = number is { } taskNumber
                ? rows.Where(x => x.Order.Number == taskNumber || EF.Functions.Like(
                    EF.Property<string>(x.File, SearchWords.Column), pattern, SearchWords.Escape))
                : rows.Where(x => EF.Functions.Like(EF.Property<string>(x.File, SearchWords.Column), pattern, SearchWords.Escape));
        }

        var total = await rows.CountAsync(cancellationToken);
        var page = await rows.OrderByDescending(x => x.File.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize)
            .Select(x => new
            {
                x.File.Id, OrderId = x.Order.Id.Value, x.Order.Number, x.File.ItemId, x.File.Kind, x.File.Name,
                x.File.ContentType, x.File.Bytes, x.File.Url, x.File.StorageKey, x.File.CreatedByName, x.File.CreatedAt,
                Item = x.Order.Items.Where(i => i.Id == x.File.ItemId).Select(i => new { i.Position, i.ModelName })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return Result.Success(new ProductionFilesPageResponse(query.Page, query.PageSize, total, [.. page.Select(x =>
            new ProductionFileRowResponse(x.Id, x.OrderId, x.Number, x.ItemId?.Value,
                x.Item?.Position, x.Item?.ModelName, x.Kind.ToString(), x.Name, x.ContentType, x.Bytes, x.Url,
                x.ContentType.StartsWith(ProductionFileTypes.ImagePrefix, StringComparison.OrdinalIgnoreCase),
                x.StorageKey is not null && ProductionFileTypes.IsViewable(x.ContentType), x.StorageKey is null,
                x.CreatedByName, x.CreatedAt))]));
    }
}
