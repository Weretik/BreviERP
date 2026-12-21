using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.SaveCustomerAlias;

namespace Counterparties.Api.Endpoints.CustomerNames.SaveCustomerAlias;

/// <summary>Cheap signed-in writes under the global soft limit; the requestId journal makes a repeat return the first answer.</summary>
internal static class SaveCustomerAliasEndpoint
{
    private const string Description = "Action Edit of «Контрагенти»; Admin or Manager (owned clients). A name is not repeated inside the card. requestId replays the same answer.";

    public static RouteHandlerBuilder MapCreate(RouteGroupBuilder group) =>
        Describe(group.MapPost("aliases", (Guid customerId, SaveCustomerAliasRequest request, ClaimsPrincipal user,
                [FromServices] ISender sender, CancellationToken cancellationToken) =>
            HandleAsync(customerId, null, request, user, sender, cancellationToken)), "Add customer alternative name");

    public static RouteHandlerBuilder MapUpdate(RouteGroupBuilder group) =>
        Describe(group.MapPut("aliases/{aliasId:guid}", (Guid customerId, Guid aliasId, SaveCustomerAliasRequest request,
                ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken) =>
            HandleAsync(customerId, aliasId, request, user, sender, cancellationToken)), "Update customer alternative name");

    private static RouteHandlerBuilder Describe(RouteHandlerBuilder endpoint, string summary) =>
        endpoint.WithSummary(summary).WithDescription(Description)
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid? aliasId, SaveCustomerAliasRequest request,
        ClaimsPrincipal user, ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new SaveCustomerAliasCommand(customerId, aliasId, request.Name, request.ExpectedRevision,
                request.RequestId, actor), cancellationToken)).ToHttpResult();
    }
}
