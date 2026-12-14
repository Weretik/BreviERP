using BuildingBlocks.Domain.Identifiers.Orders;
using Production.Application.Abstractions;
using Production.Application.Features.Files.Shared;
using Production.Application.Features.Orders.Shared;
using Production.Application.Features.Passports.Shared;

namespace Production.Application.Features.Passports.Queries.GetProductionItemPassport;

public sealed class GetProductionItemPassportHandler(IProductionDbContext db, ProductionPassports passports,
    IProductionFileStorage storage) : IQueryHandler<GetProductionItemPassportQuery, Result<ProductionFileContent>>
{
    public async ValueTask<Result<ProductionFileContent>> Handle(GetProductionItemPassportQuery query,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == new ProductionOrderId(query.OrderId) && x.DeletedAt == null,
                cancellationToken);
        var item = order?.Items.FirstOrDefault(x => x.Id == new ProductionItemId(query.ItemId));
        if (item is null) return Result<ProductionFileContent>.NotFound(OrderMessages.NotFound);
        var passport = (await passports.ForAsync([item], cancellationToken)).GetValueOrDefault(item.Id.Value);
        if (passport is null) return Result<ProductionFileContent>.NotFound(ProductionPassports.Missing);
        var content = await storage.DownloadAsync(passport.PublicUrl, cancellationToken);
        return Result.Success(new ProductionFileContent(content, "application/pdf", passport.FileName));
    }
}
