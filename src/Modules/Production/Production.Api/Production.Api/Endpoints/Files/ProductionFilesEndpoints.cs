using Production.Api.Access;
using Production.Api.Endpoints.Files.GetProductionFileContent;
using Production.Api.Endpoints.Files.GetProductionFiles;

namespace Production.Api.Endpoints.Files;

/// <summary>
/// «Файли виробничих завдань» (CAT-020, 2026-12-09): a read-only list of every task's files and the bytes of a PDF or
/// picture for the viewer. Files are added and deleted in the task.
/// </summary>
internal static class ProductionFilesEndpoints
{
    public static IEndpointRouteBuilder MapProductionFilesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/production/files").WithTags("ProductionFiles");
        GetProductionFilesEndpoint.Map(group.MapGroup("").RequireAuthorization(ProductionAccess.Files));
        GetProductionFileContentEndpoint.Map(group.MapGroup("").RequireAuthorization(ProductionAccess.FileContent));
        return app;
    }
}
