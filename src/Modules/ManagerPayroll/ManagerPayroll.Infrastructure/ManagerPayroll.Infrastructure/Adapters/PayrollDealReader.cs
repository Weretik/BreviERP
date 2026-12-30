using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using Deals.Contracts.Sales;
using ManagerPayroll.Application.Abstractions.Sources;
using ManagerPayroll.Domain.Calculation;

namespace ManagerPayroll.Infrastructure.Adapters;

/// <summary>Deals of a month from <c>Deals.Contracts</c>.</summary>
internal sealed class PayrollDealReader(IDealSalesReader deals) : IPayrollDealReader
{
    public async Task<IReadOnlyList<PayrollDeal>> ReadAsync(PayrollPeriod period, CancellationToken cancellationToken) =>
        (await deals.ReadMonthAsync(period.Year, period.Month, cancellationToken)).Select(x => new PayrollDeal(
            new DealId(x.Id), x.Title, x.CustomerName, x.ResponsibleUserId is { } id ? new UserId(id) : null,
            x.ResponsibleName, x.OpenedOn, x.PrepaidOn, x.Total, x.RetroBonus, Reason(x.Exclusion))).ToArray();

    private static LeftOutReason? Reason(MonthDealExclusion? exclusion) => exclusion switch
    {
        null => null,
        MonthDealExclusion.NoPrepayment => LeftOutReason.NoPrepayment,
        MonthDealExclusion.Failed => LeftOutReason.Failed,
        MonthDealExclusion.Currency => LeftOutReason.Currency,
        _ => throw new ArgumentOutOfRangeException(nameof(exclusion), exclusion, "Unknown reason of Deals.")
    };
}
