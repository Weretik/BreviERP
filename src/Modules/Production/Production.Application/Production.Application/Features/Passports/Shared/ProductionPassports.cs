using Production.Application.Abstractions.Sales;
using Production.Domain.Orders;

namespace Production.Application.Features.Passports.Shared;

/// <summary>
/// The model passport of each item of a task (PRD-D73): by the Catalog product the item came from, or, for an order
/// moved from the old «Цех» without one, by its model code among the Catalog sewing models.
/// </summary>
public sealed class ProductionPassports(IProductionModelReader models)
{
    public const string Missing = "Для моделі немає паспорта.";

    public async Task<IReadOnlyDictionary<int, ProductionModelPassport?>> ForAsync(IReadOnlyCollection<ProductionItem> items,
        CancellationToken cancellationToken)
    {
        var byCode = items.Any(x => x.ProductId is null && x.ModelCode is not null)
            ? (await models.ListSewingModelsAsync(cancellationToken))
                .Where(x => x.ProductId is not null)
                .GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(x => x.Key, x => x.First().ProductId!.Value, StringComparer.OrdinalIgnoreCase)
            : [];
        var result = new Dictionary<int, ProductionModelPassport?>();
        foreach (var item in items)
        {
            var productId = item.ProductId?.Value
                            ?? (item.ModelCode is { } code && byCode.TryGetValue(code.Trim(), out var id) ? id : (int?)null);
            result[item.Id.Value] = productId is { } product
                ? await models.ReadPassportAsync(product, cancellationToken)
                : null;
        }

        return result;
    }
}
