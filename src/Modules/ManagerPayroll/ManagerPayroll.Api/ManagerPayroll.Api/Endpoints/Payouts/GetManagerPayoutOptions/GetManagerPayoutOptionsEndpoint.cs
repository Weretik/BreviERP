using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Application.Features.Payouts.Queries.GetPayoutOptions;

namespace ManagerPayroll.Api.Endpoints.Payouts.GetManagerPayoutOptions;

internal static class GetManagerPayoutOptionsEndpoint
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("payout-options", HandleAsync).WithName("getManagerPayoutOptions")
            .RequireAccessAction(AccessActionAttribute.Create)
            .WithSummary("Accounts and expense categories for a payout")
            .WithDescription("Page access:manager-payroll, action Create. Active UAH accounts and expense categories of " +
                             "«Бухгалтерія» the expense of a paid salary may use.")
            .Produces<PayoutChoices>();

    private static async Task<IResult> HandleAsync([FromServices] ISender sender, CancellationToken cancellationToken) =>
        (await sender.Send(new GetPayoutOptionsQuery(), cancellationToken)).ToHttpResult();
}
