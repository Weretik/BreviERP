using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;

namespace Counterparties.Api.Endpoints.CustomerNames.SaveLegalEntity;

/// <summary>Cheap signed-in writes under the global soft limit; the requestId journal makes a repeat return the first answer.</summary>
internal static class SaveLegalEntityEndpoint
{
    private const string Description = "Action Edit of «Контрагенти»; Admin or Manager (owned clients). One ЄДРПОУ/ІПН belongs to one client: 409 names the card that has it. The first entity is primary. requestId replays the same answer.";

    public static RouteHandlerBuilder MapCreate(RouteGroupBuilder group) =>
        Describe(group.MapPost("legal-entities", (Guid customerId, SaveLegalEntityRequest request, ClaimsPrincipal user,
                [FromServices] ISender sender, CancellationToken cancellationToken) =>
            HandleAsync(customerId, null, request, user, sender, cancellationToken)), "Add customer legal entity");

    public static RouteHandlerBuilder MapUpdate(RouteGroupBuilder group) =>
        Describe(group.MapPut("legal-entities/{legalEntityId:guid}", (Guid customerId, Guid legalEntityId, SaveLegalEntityRequest request,
                ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken) =>
            HandleAsync(customerId, legalEntityId, request, user, sender, cancellationToken)), "Update customer legal entity");

    private static RouteHandlerBuilder Describe(RouteHandlerBuilder endpoint, string summary) =>
        endpoint.WithSummary(summary).WithDescription(Description)
            .RequireAccessAction(AccessActionAttribute.Edit)
            .Produces<CustomerDetail>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, Guid? legalEntityId, SaveLegalEntityRequest request,
        ClaimsPrincipal user, ISender sender, CancellationToken cancellationToken)
    {
        var actor = CustomerActorClaims.Read(user);
        return actor is null
            ? Results.Forbid()
            : (await sender.Send(new SaveLegalEntityCommand(customerId, legalEntityId, request.Input, request.ExpectedRevision,
                request.RequestId, actor), cancellationToken)).ToHttpResult();
    }
}
