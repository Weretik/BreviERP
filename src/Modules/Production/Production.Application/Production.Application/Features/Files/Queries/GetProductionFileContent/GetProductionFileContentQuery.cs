using Production.Application.Features.Files.Shared;

namespace Production.Application.Features.Files.Queries.GetProductionFileContent;

/// <summary>
/// The bytes of a task's PDF or picture for the viewer of «Файли виробничих завдань»: the CDN sends no CORS headers,
/// so the Admin reads them through the API. Any other file, a deleted one and an old Google Drive link are 404.
/// </summary>
public sealed record GetProductionFileContentQuery(int Id) : IQuery<Result<ProductionFileContent>>;
