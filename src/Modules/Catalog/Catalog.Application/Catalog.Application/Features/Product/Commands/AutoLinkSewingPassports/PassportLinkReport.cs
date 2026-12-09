namespace Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

/// <summary>What auto-link did with each file, in request order, and the totals for the Admin summary.</summary>
public sealed record PassportLinkReport(IReadOnlyList<PassportLinkResult> Files, int Linked, int AlreadyLinked, int NotMatched)
{
    public static PassportLinkReport From(IReadOnlyList<PassportLinkResult> files) => new(files,
        files.Count(x => x.Status == PassportLinkStatus.Linked),
        files.Count(x => x.Status == PassportLinkStatus.AlreadyLinked),
        files.Count(x => x.Status == PassportLinkStatus.NotMatched));
}

/// <param name="Status">One of <see cref="PassportLinkStatus"/>.</param>
/// <param name="Reason">One of <see cref="PassportLinkReason"/> when not matched.</param>
/// <param name="ProductId">The model found by the article numbers, when exactly one was found.</param>
public sealed record PassportLinkResult(
    int MediaFileId,
    string FileName,
    string Status,
    string? Reason = null,
    int? ProductId = null,
    string? ModelCode = null,
    string? ModelName = null);

public static class PassportLinkStatus
{
    public const string Linked = "linked";
    public const string AlreadyLinked = "alreadyLinked";
    public const string NotMatched = "notMatched";
}

public static class PassportLinkReason
{
    public const string NoArticleNumbers = "noArticleNumbers";
    public const string ArticlesNotFound = "articlesNotFound";
    public const string ArticlesOfDifferentModels = "articlesOfDifferentModels";
    public const string ModelHasOtherPassport = "modelHasOtherPassport";
    public const string NotADocument = "notADocument";
    public const string FileNotFound = "fileNotFound";
}
