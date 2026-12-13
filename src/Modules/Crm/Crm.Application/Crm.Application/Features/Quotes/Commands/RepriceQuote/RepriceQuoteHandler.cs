using BuildingBlocks.Domain.Identifiers.Products;
using Crm.Domain.Quotes;
using Crm.Application.Features.Quotes.Commands.ImportQuotes;
using Crm.Application.Features.Quotes.Shared;
using Crm.Application.Features.Quotes.Shared.Access;
using Crm.Application.Features.Quotes.Shared.Catalog;
using Crm.Application.Features.Quotes.Shared.Mapping;
using Crm.Application.Features.Quotes.Shared.Persistence;
using Crm.Application.Abstractions.Quotes;
using Crm.Domain.Quotes.Enums;
using Crm.Domain.Quotes.Items;
using Crm.Application.Abstractions.Quotes.Products;

namespace Crm.Application.Features.Quotes.Commands.RepriceQuote;

public sealed class RepriceQuoteHandler(
    IQuoteStore store, IQuoteStaffReader staff, IQuoteCatalogReader catalog, TimeProvider clock,
    IQuoteSewingCalculator? sewing = null, IQuoteModelCompositionReader? models = null)
    : ICommandHandler<RepriceQuoteCommand, Result<QuoteRepriceReport>>
{
    public async ValueTask<Result<QuoteRepriceReport>> Handle(RepriceQuoteCommand command,
        CancellationToken cancellationToken)
    {
        var quote = await store.LoadAsync(command.Id, cancellationToken);
        if (quote is null || !command.Actor.CanAccess(quote)) return Result.NotFound(QuoteMessages.NotFound);
        if (quote.Version != command.Version) return Result.Conflict(QuoteMessages.Stale);

        var productIds = quote.Items.Where(x => x.ProductId is not null).Select(x => x.ProductId!.Value.Value).Distinct()
            .ToArray();
        var products = productIds.Length == 0
            ? new Dictionary<int, QuoteCatalogProduct>()
            : await catalog.GetAsync(productIds, cancellationToken);

        var now = clock.GetUtcNow();
        var changes = new List<QuoteRepriceChange>();
        var unavailable = new List<QuoteRepriceProblem>();
        foreach (var item in quote.Items.Where(x => x.ProductId is not null && x.Kind != QuoteItemKind.CustomSewing)
                     .OrderBy(x => x.Position))
        {
            products.TryGetValue(item.ProductId!.Value.Value, out var product);
            var otherFabrics = item.Options.Where(x => IsOtherFabric(item, x)).OrderBy(x => x.Position).ToArray();
            if (otherFabrics.Length > 0)
                await RepriceOtherFabricsAsync(item, otherFabrics, command.Apply, now, changes, unavailable,
                    cancellationToken);
            foreach (var option in item.Options.Where(x => !IsOtherFabric(item, x)).OrderBy(x => x.Position))
            {
                var current = CurrentPrices(item, option, product, out var reason);
                if (current is null)
                {
                    unavailable.Add(new QuoteRepriceProblem(option.Id.Value, item.Name, option.Title, reason));
                    continue;
                }

                if (option.Retail.Source == current.Retail && option.Wholesale.Source == current.Wholesale &&
                    option.Large.Source == current.Large) continue;

                var before = option.Sources();
                if (command.Apply) option.ReplaceSourcePrices(current.Retail, current.Wholesale, current.Large, now);
                changes.Add(new QuoteRepriceChange(option.Id.Value, item.Name, option.Title, before,
                    new QuoteTierPricesResponse(current.Retail, current.Wholesale, current.Large)));
            }
        }

        foreach (var item in quote.Items.Where(x => x.Kind == QuoteItemKind.CustomSewing).OrderBy(x => x.Position))
            await RepriceCustomAsync(item, command.Apply, now, changes, unavailable, cancellationToken);

        var applied = command.Apply && changes.Count > 0;
        if (applied)
        {
            var actor = await staff.PersonAsync(command.Actor, cancellationToken);
            if (actor is null) return Result.Forbidden(QuoteMessages.ActorUnknown);
            quote.Touch(now);
            quote.Record(QuoteEventKind.Repriced, actor, $"Оновлено цін: {changes.Count}", now);
            try
            {
                await store.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Conflict(QuoteMessages.Stale);
            }
        }

        return Result.Success(new QuoteRepriceReport(applied, quote.Version, changes, unavailable));
    }

    private static bool IsOtherFabric(QuoteItem item, QuoteItemOption option) =>
        item.Kind == QuoteItemKind.Sewing && option.ArticleId is null && option.Fabrics.Count > 0;

    /// <summary>A model row in another fabric is priced again from the model's current shared lines (R-27).</summary>
    private async Task RepriceOtherFabricsAsync(QuoteItem item, IReadOnlyList<QuoteItemOption> options, bool apply,
        DateTimeOffset now, List<QuoteRepriceChange> changes, List<QuoteRepriceProblem> unavailable,
        CancellationToken cancellationToken)
    {
        var model = sewing is null || models is null ? null : await models.ReadAsync(item.ProductId!.Value.Value, cancellationToken);
        if (model is null)
        {
            unavailable.AddRange(options.Select(x =>
                new QuoteRepriceProblem(x.Id.Value, item.Name, x.Title, "Модель видалено з каталогу.")));
            return;
        }

        var composition = new QuoteSewingComposition(
            options.Select(Variant).ToArray(),
            model.Lines.Select(x => new QuoteSewingLine(x.Kind, x.ReferenceId, x.Quantity, x.ManualMinutes, x.CostCode))
                .ToArray());
        var calculation = await sewing!.CalculateAsync(composition, cancellationToken);
        Apply(item, options, calculation, apply, now, changes, unavailable);
    }

    private static QuoteSewingVariant Variant(QuoteItemOption option) =>
        new(option.Fabrics.OrderBy(f => f.Position).Select(f => new QuoteSewingFabric(f.FabricId.Value, f.Meters)).ToArray());

    /// <summary>A «Виріб з нуля» is priced again from its saved composition by the Catalog formula (R-20).</summary>
    private async Task RepriceCustomAsync(QuoteItem item, bool apply, DateTimeOffset now,
        List<QuoteRepriceChange> changes, List<QuoteRepriceProblem> unavailable, CancellationToken cancellationToken)
    {
        var options = item.Options.OrderBy(x => x.Position).ToArray();
        if (sewing is null)
        {
            unavailable.AddRange(options.Select(x =>
                new QuoteRepriceProblem(x.Id.Value, item.Name, x.Title, "Розрахунок виробу з нуля недоступний.")));
            return;
        }

        if (item.Lines.Count == 0 || options.Any(x => x.Fabrics.Count == 0))
        {
            unavailable.AddRange(options.Select(x =>
                new QuoteRepriceProblem(x.Id.Value, item.Name, x.Title, QuoteImportMapper.MissingCompositionReason)));
            return;
        }

        var composition = new QuoteSewingComposition(
            options.Select(Variant).ToArray(),
            item.Lines.OrderBy(x => x.Position)
                .Select(x => new QuoteSewingLine(x.Kind, x.ReferenceId, x.Quantity, x.ManualMinutes, x.CostCode)).ToArray());
        var calculation = await sewing.CalculateAsync(composition, cancellationToken);
        Apply(item, options, calculation, apply, now, changes, unavailable);
    }

    private static void Apply(QuoteItem item, IReadOnlyList<QuoteItemOption> options, QuoteSewingCalculation calculation,
        bool apply, DateTimeOffset now, List<QuoteRepriceChange> changes, List<QuoteRepriceProblem> unavailable)
    {
        for (var index = 0; index < options.Count; index++)
        {
            var option = options[index];
            var variant = calculation.Variants[index];
            if (variant.Prices is not { } current)
            {
                unavailable.Add(new QuoteRepriceProblem(option.Id.Value, item.Name, option.Title,
                    Problems(variant.Problems, "Не вдалося порахувати ціну.")));
                continue;
            }

            if (option.Retail.Source == current.Retail && option.Wholesale.Source == current.Wholesale &&
                option.Large.Source == current.Large)
            {
                // A row saved before R-36 gets its cost without counting as a price change.
                if (apply && option.FullCost is null) option.WithCost(variant.FullCost);
                continue;
            }

            var before = option.Sources();
            if (apply) option.ReplaceSourcePrices(current.Retail, current.Wholesale, current.Large, now, variant.FullCost);
            changes.Add(new QuoteRepriceChange(option.Id.Value, item.Name, option.Title, before,
                new QuoteTierPricesResponse(current.Retail, current.Wholesale, current.Large)));
        }
    }

    private static QuoteTierPrices? CurrentPrices(QuoteItem item, QuoteItemOption option, QuoteCatalogProduct? product,
        out string reason)
    {
        reason = "Товар видалено з каталогу.";
        if (product is null) return null;
        if (!product.IsActive)
        {
            reason = "Товар вимкнений у каталозі.";
            return null;
        }

        if (item.Kind == QuoteItemKind.Ppe)
        {
            reason = Problems(product.Problems, "Немає ціни в каталозі.");
            return product.Prices;
        }

        var variant = product.Variants.FirstOrDefault(x => x.ArticleId == option.ArticleId?.Value);
        if (variant is null || !variant.IsActive)
        {
            reason = "Варіант тканини видалено або вимкнено.";
            return null;
        }

        reason = Problems(variant.Problems, "Немає опублікованої ціни.");
        return variant.Prices;
    }

    private static string Problems(IReadOnlyList<string> problems, string fallback) =>
        problems.Count == 0 ? fallback : string.Join(", ", problems);
}
