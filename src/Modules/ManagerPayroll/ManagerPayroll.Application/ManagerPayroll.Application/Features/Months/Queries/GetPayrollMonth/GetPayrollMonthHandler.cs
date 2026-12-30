using ManagerPayroll.Application.Features.Months.Shared;

namespace ManagerPayroll.Application.Features.Months.Queries.GetPayrollMonth;

/// <summary>
/// The month as paid and as counted now: saved days and payouts as projections, the deals through Deals' contract, the
/// expense states through Accounting's.
/// </summary>
public sealed class GetPayrollMonthHandler(IManagerPayrollDbContext db, IPayrollDealReader dealReader,
    IPayrollStaffReader staff, IPayrollExpenseBook expenses)
    : IQueryHandler<GetPayrollMonthQuery, Result<ManagerPayrollMonthDto>>
{
    public async ValueTask<Result<ManagerPayrollMonthDto>> Handle(GetPayrollMonthQuery query,
        CancellationToken cancellationToken)
    {
        var parsed = PayrollPeriod.Create(query.Month);
        if (parsed.IsFailure) return parsed.Error!.ToResult<ManagerPayrollMonthDto>();
        var period = parsed.Value;

        var saved = await SavedSalaries.ReadAsync(db, period, cancellationToken);
        var rates = await RatesInForce.OfAsync(db, period, cancellationToken);
        var deals = await MonthDeals.ReadAsync(db, dealReader, period, cancellationToken);
        var responsibles = deals.All.Where(x => x.LeftOut is null).Select(x => x.ResponsibleUserId).OfType<UserId>()
            .Distinct().ToArray();
        var managers = await staff.ListAsync(responsibles, cancellationToken);
        var paid = saved.Managers.Values.Where(x => x.Payout is not null).ToDictionary(x => x.UserId, x => x.Payout!);
        var states = await expenses.FindAsync(paid.Values.Select(x => x.Id).ToArray(), cancellationToken);

        var rows = new List<ManagerSalaryDto>();
        foreach (var (userId, payout) in paid)
            rows.Add(SalaryRows.Paid(userId, payout, states.TryGetValue(payout.Id, out var active) ? active : null));
        foreach (var manager in managers.Where(x => !paid.ContainsKey(x.Id)))
        {
            var days = SalaryDays.Create(saved.WorkDays, saved.Managers.GetValueOrDefault(manager.Id)?.WorkedDays);
            if (days.IsFailure) return days.Error!.ToResult<ManagerPayrollMonthDto>();
            rows.Add(SalaryRows.Counted(manager, SalaryCalculation.Of(rates, days.Value, deals.Unpaid(manager.Id))));
        }

        var accrued = rows.Sum(x => x.Accrued);
        var paidSum = paid.Values.Sum(x => x.Amount);
        return Result.Success(new ManagerPayrollMonthDto(period.ToString(), saved.WorkDays, rates.CommissionPercent,
            rates.FixedAmount, accrued, paidSum, accrued - paidSum,
            rows.OrderBy(x => x.Name, StringComparer.Ordinal).ToArray(),
            LeftOut(period, deals, managers, paid.Keys)));
    }

    private static LeftOutDealDto[] LeftOut(PayrollPeriod period, MonthDeals deals,
        IReadOnlyList<PayrollManager> managers, IReadOnlyCollection<UserId> paid)
    {
        var names = managers.ToDictionary(x => x.Id, x => x.Name);
        return deals.All.Select(deal => (Deal: deal, Reason: ReasonOf(deal))).Where(x => x.Reason is not null)
            .Select(x => new LeftOutDealDto(x.Deal.Id.Value, x.Deal.Title, x.Deal.CustomerName,
                x.Deal.ResponsibleUserId is { } id ? names.GetValueOrDefault(id) ?? x.Deal.ResponsibleName : x.Deal.ResponsibleName,
                x.Deal.OpenedOn, x.Deal.PrepaidOn, x.Deal.Total - x.Deal.RetroBonus, x.Reason!.Value))
            .ToArray();

        LeftOutReason? ReasonOf(PayrollDeal deal)
        {
            if (deals.PaidIn(deal.Id) is { } payout)
                return payout.Period == period && payout.UserId == deal.ResponsibleUserId ? null : LeftOutReason.AlreadyPaid;
            if (deal.LeftOut is { } reason) return reason;
            if (deal.ResponsibleUserId is not { } manager) return LeftOutReason.NoManager;
            if (paid.Contains(manager)) return LeftOutReason.AfterPayout;
            return names.ContainsKey(manager) ? null : LeftOutReason.NoManager;
        }
    }
}
