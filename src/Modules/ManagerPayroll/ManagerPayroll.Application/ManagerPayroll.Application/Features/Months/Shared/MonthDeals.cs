namespace ManagerPayroll.Application.Features.Months.Shared;

/// <summary>
/// The deals of a month and which of them are already in a payout, of any month or manager. The report and the payout pick a
/// manager's deals here, so both count the same (MPAY-001 R-01, R-08).
/// </summary>
internal sealed class MonthDeals
{
    private readonly IReadOnlyDictionary<DealId, PaidDeal> _paid;

    private MonthDeals(IReadOnlyList<PayrollDeal> all, IReadOnlyDictionary<DealId, PaidDeal> paid)
    {
        All = all;
        _paid = paid;
    }

    public IReadOnlyList<PayrollDeal> All { get; }

    public static async Task<MonthDeals> ReadAsync(IManagerPayrollDbContext db, IPayrollDealReader reader,
        PayrollPeriod period, CancellationToken cancellationToken)
    {
        var deals = await reader.ReadAsync(period, cancellationToken);
        var ids = deals.Select(x => x.Id).ToList();
        var paid = ids.Count == 0
            ? []
            : await db.Months.AsNoTracking()
                .SelectMany(x => x.Salaries, (month, salary) => new { month.Period, salary.UserId, salary.Payout })
                .Where(x => x.Payout != null)
                .SelectMany(x => x.Payout!.Deals, (x, deal) => new { deal.DealId, x.Period, x.UserId })
                .Where(x => ids.Contains(x.DealId))
                .ToListAsync(cancellationToken);
        return new MonthDeals(deals, paid.ToDictionary(x => x.DealId, x => new PaidDeal(x.Period, x.UserId)));
    }

    /// <summary>The sales of a manager nobody was paid for yet.</summary>
    public IReadOnlyList<SalaryDeal> Unpaid(UserId manager) => All
        .Where(x => x.LeftOut is null && x.ResponsibleUserId == manager && !_paid.ContainsKey(x.Id))
        .Select(x => new SalaryDeal(x.Id, x.Title, x.CustomerName, x.OpenedOn, x.PrepaidOn!.Value, x.Total, x.RetroBonus))
        .ToArray();

    public PaidDeal? PaidIn(DealId id) => _paid.TryGetValue(id, out var paid) ? paid : null;
}

/// <summary>The month and manager of the payout a deal is in.</summary>
internal readonly record struct PaidDeal(PayrollPeriod Period, UserId UserId);
