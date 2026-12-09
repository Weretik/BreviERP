namespace Production.Application.Features.Files.Queries.GetProductionFiles;

/// <summary>
/// «Файли виробничих завдань» (CAT-020, 2026-12-09): files of every production task, the last added first. Read-only: files are
/// added and deleted in the task. Everyone with the page sees every task's files, as everyone with production orders
/// sees every order.
/// </summary>
/// <param name="Search">Words of the file name; a word like «Ц-00012», «ц12» or «12» also finds the task by number.</param>
/// <param name="Type">image (pictures), document (everything else) or null for all.</param>
public sealed record GetProductionFilesQuery(string? Search, string? Type, int Page, int PageSize)
    : IQuery<Result<ProductionFilesPageResponse>>;
