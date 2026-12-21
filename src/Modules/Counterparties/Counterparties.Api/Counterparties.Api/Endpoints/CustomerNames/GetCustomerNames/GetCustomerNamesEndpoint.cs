using Counterparties.Application.Abstractions.Customers.Views.Names;
using Counterparties.Application.Features.Customers.Queries.GetCustomerNames;

namespace Counterparties.Api.Endpoints.CustomerNames.GetCustomerNames;

/// <summary>A cheap signed-in read under the global soft limit.</summary>
internal static class GetCustomerNamesEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapGet("", HandleAsync)
            .WithSummary("Get customer legal entities and names")
            .WithDescription("Legal entities (the primary one first) and alternative names of a client. Every staff member with access to «Контрагенти», «Угоди», «Відправки» or «Фінансові операції», for every client: the forms there choose the entity.")
            .Produces<CustomerNamesView>()
            .ProducesProblem(StatusCodes.Status404NotFound);

    private static async Task<IResult> HandleAsync(Guid customerId, [FromServices] ISender sender,
        CancellationToken cancellationToken) =>
        (await sender.Send(new GetCustomerNamesQuery(customerId), cancellationToken)).ToHttpResult();
}
