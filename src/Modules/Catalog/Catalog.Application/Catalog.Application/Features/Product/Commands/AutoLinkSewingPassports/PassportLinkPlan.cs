using Catalog.Application.Abstractions.Media;
using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

/// <summary>
/// Decides, without touching the database, which model each file belongs to (CAT-020 R-09). Two files of one request
/// for one model: the first wins.
/// </summary>
public sealed class PassportLinkPlan
{
    private PassportLinkPlan(IReadOnlyList<PassportLinkResult> results, IReadOnlyDictionary<int, int> toAttach)
    {
        Results = results;
        ToAttach = toAttach;
    }

    public IReadOnlyList<PassportLinkResult> Results { get; }

    /// <summary>Product id → library file id of the passports to attach.</summary>
    public IReadOnlyDictionary<int, int> ToAttach { get; }

    public static PassportLinkPlan Make(AutoLinkSewingPassportsCommand command,
        IReadOnlyDictionary<int, ProductMediaFile> files, IReadOnlyList<SewingModelSkuRow> models)
    {
        var bySku = models.SelectMany(model => model.Skus.Select(sku => (sku, model))).ToLookup(x => x.sku, x => x.model);
        var toAttach = new Dictionary<int, int>();
        var results = command.Files.Select(file =>
        {
            if (!files.TryGetValue(file.MediaFileId, out var stored)) return NotMatched(file, PassportLinkReason.FileNotFound);
            if (!stored.IsDocument) return NotMatched(file, PassportLinkReason.NotADocument);
            var numbers = PassportFileName.ArticleNumbers(file.FileName);
            if (numbers.Count == 0) return NotMatched(file, PassportLinkReason.NoArticleNumbers);
            var owners = numbers.SelectMany(number => bySku[number]).DistinctBy(x => x.ProductId).ToList();
            if (owners.Count == 0) return NotMatched(file, PassportLinkReason.ArticlesNotFound);
            if (owners.Count > 1) return NotMatched(file, PassportLinkReason.ArticlesOfDifferentModels);

            var model = owners[0];
            var current = toAttach.TryGetValue(model.ProductId, out var planned) ? planned : model.PassportMediaFileId?.Value;
            if (current == file.MediaFileId) return Found(file, model, PassportLinkStatus.AlreadyLinked);
            if (toAttach.ContainsKey(model.ProductId) || (current is not null && !command.ReplaceExisting))
                return Found(file, model, PassportLinkStatus.NotMatched, PassportLinkReason.ModelHasOtherPassport);
            toAttach[model.ProductId] = file.MediaFileId;
            return Found(file, model, PassportLinkStatus.Linked);
        }).ToList();
        return new PassportLinkPlan(results, toAttach);
    }

    private static PassportLinkResult NotMatched(PassportFileInput file, string reason) =>
        new(file.MediaFileId, file.FileName, PassportLinkStatus.NotMatched, reason);

    private static PassportLinkResult Found(PassportFileInput file, SewingModelSkuRow model, string status,
        string? reason = null) =>
        new(file.MediaFileId, file.FileName, status, reason, model.ProductId, model.ModelCode, model.Name);
}
