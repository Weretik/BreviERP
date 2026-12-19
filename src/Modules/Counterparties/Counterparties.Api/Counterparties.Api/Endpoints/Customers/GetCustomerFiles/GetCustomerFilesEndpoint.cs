using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;

namespace Counterparties.Api.Endpoints.Customers.GetCustomerFiles;

/// <summary>«Файли» of a client card (CP-003 R-08). A cheap signed-in read under the global soft limit.</summary>
internal static class GetCustomerFilesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync)
            .WithSummary("Get customer files")
            .WithDescription("Every staff member with access to «Контрагенти», for every client. The not deleted files, newest first, at most 500, with who uploaded them.")
            .Produces<IReadOnlyList<CustomerFileView>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetCustomerFilesQuery(customerId), cancellationToken)).ToHttpResult();
}
