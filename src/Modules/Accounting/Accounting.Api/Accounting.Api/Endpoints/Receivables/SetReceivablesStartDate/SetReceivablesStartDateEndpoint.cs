using Accounting.Application.Features.Receivables.Commands.SetReceivablesStartDate;
using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Api.Endpoints.Receivables.SetReceivablesStartDate;

internal static class SetReceivablesStartDateEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("policy", HandleAsync).WithName("setReceivablesStartDate")
            .WithSummary("Set or clear the start date of client debts")
            .WithDescription("Page access:receivables-settings (edit). Deals and payments before the date leave the client debt.")
            .RequireAuthorization(ReceivablesAccess.Settings)
            .Produces<ReceivablesPolicyResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(ReceivablesStartDateInput input, ClaimsPrincipal user,
        [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new SetReceivablesStartDateCommand(input.StartDate, input.Version, AccountingAccess.By(user)),
            cancellationToken)).ToHttpResult();
}
