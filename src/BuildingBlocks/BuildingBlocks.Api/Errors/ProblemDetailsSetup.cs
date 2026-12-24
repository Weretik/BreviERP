using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Api.Errors;

/// <summary>
/// Completes every ProblemDetails the API writes, also the ones that do not come from a result (binding failures,
/// empty 401/403/404/429 answers filled by status code pages, unhandled exceptions): a <c>code</c> by status and the
/// request's <c>traceId</c>, unless the answer already has its own.
/// </summary>
public static class ProblemDetailsSetup
{
    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services) =>
        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            var extensions = context.ProblemDetails.Extensions;
            var status = context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode;
            extensions.TryAdd("code", ProblemCodes.ForStatus(status));
            extensions.TryAdd("traceId", Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);
        });
}
