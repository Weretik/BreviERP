using Accounting.Application.Features.Receivables.Commands.SetCustomerOpeningBalance;
using Accounting.Application.Features.Receivables.Shared;

namespace Accounting.Api.Endpoints.Receivables.SetCustomerOpeningBalance;

internal static class SetCustomerOpeningBalanceEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapPut("customers/{customerId:guid}/opening-balance", HandleAsync).WithName("setCustomerOpeningBalance")
            .WithSummary("Enter, change or remove the opening balance of a client")
            .WithDescription("Page access:receivables-settings (edit). 0 removes it; it counts only while a start date is set.")
            .RequireAuthorization(ReceivablesAccess.Settings)
            .Produces<CustomerOpeningBalanceResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

    private static async Task<IResult> HandleAsync(Guid customerId, CustomerOpeningBalanceInput input,
        ClaimsPrincipal user, [FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new SetCustomerOpeningBalanceCommand(customerId, input.AmountMinor, input.Comment,
            input.Version, AccountingAccess.By(user)), cancellationToken)).ToHttpResult();
}
