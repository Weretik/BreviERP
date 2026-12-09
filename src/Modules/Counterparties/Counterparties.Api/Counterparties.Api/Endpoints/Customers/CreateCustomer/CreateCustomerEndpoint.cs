using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Api.Access;
using Counterparties.Application.Features.Customers.Commands.CreateCustomer;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Customers.CreateCustomer;

internal static class CreateCustomerEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPost("", HandleAsync)
            .WithSummary("Create customer")
            .WithDescription("Admin or Manager, server-owned actor. Customer owner scope enforced; merge is Admin-only. Mutation requestId replays the same payload; revisions protect existing roots.")
            .Produces<CustomerDetail>(StatusCodes.Status201Created);

    private static async Task<IResult> HandleAsync(CreateCustomerRequest request, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        if (actor is null) return Results.Forbid();
        var result = await sender.Send(new CreateCustomerCommand(request.Input, request.RequestId, actor),
            cancellationToken);
        return result.IsSuccess
            ? Results.CreatedAtRoute("getCounterpartyCustomer", new { customerId = result.Value.PublicId }, result.Value)
            : result.ToHttpResult();
    }
}
