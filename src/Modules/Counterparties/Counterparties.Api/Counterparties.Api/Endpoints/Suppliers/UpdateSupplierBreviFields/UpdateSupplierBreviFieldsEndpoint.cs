using Counterparties.Application.Features.Suppliers.Commands.UpdateSupplierBreviFields;
using BuildingBlocks.Api.Errors;

namespace Counterparties.Api.Endpoints.Suppliers.UpdateSupplierBreviFields;

/// <summary>Activity and notes: always editable, also for a KeepinCRM supplier.</summary>
internal static class UpdateSupplierBreviFieldsEndpoint
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapPut("{id:int}/brevi-fields", HandleAsync)
            .WithSummary("Change the fields Brevi always owns")
            .WithDescription("isActive («Використовувати в проєкті») and notes, for any supplier including a KeepinCRM one.");

    private static async Task<IResult> HandleAsync(int id, UpdateSupplierBreviFieldsRequest request,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new UpdateSupplierBreviFieldsCommand(id, request.IsActive, request.Notes),
            cancellationToken)).ToHttpResult();
}

public sealed record UpdateSupplierBreviFieldsRequest(bool IsActive, string? Notes = null);
