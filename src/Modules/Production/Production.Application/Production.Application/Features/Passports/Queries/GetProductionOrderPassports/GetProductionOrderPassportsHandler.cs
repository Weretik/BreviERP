using BuildingBlocks.Domain.Identifiers.Orders;
using Production.Application.Abstractions;
using Production.Application.Features.Orders.Shared;
using Production.Application.Features.Passports.Shared;

namespace Production.Application.Features.Passports.Queries.GetProductionOrderPassports;

public sealed class GetProductionOrderPassportsHandler(IProductionDbContext db, ProductionPassports passports)
    : IQueryHandler<GetProductionOrderPassportsQuery, Result<ProductionOrderPassportsResponse>>
{
    public async ValueTask<Result<ProductionOrderPassportsResponse>> Handle(GetProductionOrderPassportsQuery query,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.AsNoTracking().Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == new ProductionOrderId(query.OrderId) && x.DeletedAt == null,
                cancellationToken);
        if (order is null) return Result<ProductionOrderPassportsResponse>.NotFound(OrderMessages.NotFound);
        var items = order.Items.OrderBy(x => x.Position).ToList();
        var found = await passports.ForAsync(items, cancellationToken);
        return Result.Success(new ProductionOrderPassportsResponse(order.Id.Value, [.. items.Select(item =>
        {
            var passport = found.GetValueOrDefault(item.Id.Value);
            return new ProductionItemPassportResponse(item.Id.Value, item.Position, item.ModelCode, item.ModelName,
                passport is not null, passport?.FileName, passport?.PageCount);
        })]));
    }
}
