using BuildingBlocks.Domain.Identifiers.Products;
using Microsoft.Extensions.Logging;
using Catalog.Application.Abstractions;
using Catalog.Application.Abstractions.Media;
using Catalog.Application.Features.Product.Shared.Passports;
using ProductEntity = Catalog.Domain.Products.Product;

namespace Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

/// <summary>
/// One library read for all files, one query for every article number, one tracked load of the models to change and
/// one SaveChanges (database rules: no queries in loops).
/// </summary>
public sealed class AutoLinkSewingPassportsHandler(
    ICatalogRepository<ProductEntity> repository,
    ICatalogReadRepository<ProductEntity> reader,
    IProductMediaReader media,
    TimeProvider timeProvider,
    ILogger<AutoLinkSewingPassportsHandler> logger) : ICommandHandler<AutoLinkSewingPassportsCommand, Result<PassportLinkReport>>
{
    public async ValueTask<Result<PassportLinkReport>> Handle(AutoLinkSewingPassportsCommand command,
        CancellationToken cancellationToken)
    {
        var files = await media.GetFilesAsync(command.Files.Select(x => x.MediaFileId).ToList(), cancellationToken);
        var numbers = command.Files.SelectMany(x => PassportFileName.ArticleNumbers(x.FileName)).Distinct().ToList();
        var models = numbers.Count == 0 ? [] : await reader.ListAsync(new SewingModelsBySkuSpec(numbers), cancellationToken);
        var plan = PassportLinkPlan.Make(command, files, models);

        if (plan.ToAttach.Count > 0)
        {
            var now = timeProvider.GetUtcNow();
            var products = await repository.ListAsync(new ProductsForPassportSpec(plan.ToAttach.Keys.ToList()), cancellationToken);
            // Only sewing models are planned, so attaching cannot break a rule.
            foreach (var product in products)
                product.AttachPassport(new MediaFileId(plan.ToAttach[product.Id.Value]), now).ThrowIfFailure();
            await repository.SaveChangesAsync(cancellationToken);
        }

        var report = PassportLinkReport.From(plan.Results);
        logger.LogInformation("Passport auto-link: {Linked} linked, {AlreadyLinked} already linked, {NotMatched} not matched",
            report.Linked, report.AlreadyLinked, report.NotMatched);
        return Result.Success(report);
    }
}
