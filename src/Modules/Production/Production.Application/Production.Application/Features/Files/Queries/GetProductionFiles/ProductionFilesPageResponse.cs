namespace Production.Application.Features.Files.Queries.GetProductionFiles;

/// <param name="Total">Files that match, on every page.</param>
public sealed record ProductionFilesPageResponse(int Page, int PageSize, int Total, IReadOnlyList<ProductionFileRowResponse> Items);

/// <summary>One file of a task, with the task and the item it belongs to.</summary>
/// <param name="OrderNumber">The task number; the Admin shows it as «Ц-00012».</param>
/// <param name="ItemId">Null for a file of the whole task (or of an item removed since).</param>
/// <param name="ItemPosition">The item's number in the task, from 1.</param>
/// <param name="ItemName">The item's model name.</param>
/// <param name="Kind">Sizes, Application, Extra or Photo: the block of the task the file was added in.</param>
/// <param name="IsImage">A picture (<c>image/*</c>); otherwise a document.</param>
/// <param name="IsViewable">A PDF or a raster picture: <c>getProductionFileContent</c> returns its bytes for the viewer.</param>
/// <param name="IsOldLink">A Google Drive link moved from the old «Цех»; only the link opens it.</param>
public sealed record ProductionFileRowResponse(
    int Id, int OrderId, int OrderNumber, int? ItemId, int? ItemPosition, string? ItemName, string Kind, string Name,
    string ContentType, long Bytes, string Url, bool IsImage, bool IsViewable, bool IsOldLink, string CreatedByName,
    DateTimeOffset CreatedAt);
