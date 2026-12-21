using Production.Application.Features.Timesheet.Queries.GetTimesheetMonth;
using BuildingBlocks.Api.Errors;

namespace Production.Api.Endpoints.Timesheet.GetTimesheetMonth;

/// <summary>The grid of a month: workers by dates.</summary>
internal static class GetTimesheetMonthEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("months/{month}", HandleAsync).WithName("getTimesheetMonth")
            .WithSummary("«Табель робочого часу» of a month: workers by dates")
            .Produces<TimesheetGridResponse>();

    private static async Task<IResult> HandleAsync(string month, ClaimsPrincipal user, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        user.Actor() is { } actor
            ? (await sender.Send(new GetTimesheetMonthQuery(actor, month), cancellationToken)).ToHttpResult()
            : Results.Forbid();
}
