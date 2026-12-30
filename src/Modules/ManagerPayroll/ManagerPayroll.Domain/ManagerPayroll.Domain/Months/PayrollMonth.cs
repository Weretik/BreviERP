using BuildingBlocks.Domain.Entity;
using ManagerPayroll.Domain.Calculation;
using ManagerPayroll.Domain.Months.Events;
using ManagerPayroll.Domain.Months.Payouts;

namespace ManagerPayroll.Domain.Months;

/// <summary>
/// The managers' salary of one month (MPAY-001): the aggregate root, one per month. Days and payouts change only here, so
/// «a manager is paid once and a paid salary is frozen» holds in one place. Every change raises <see cref="Version"/>.
/// </summary>
public sealed class PayrollMonth : DomainEventSource, IAggregateRoot
{
    private readonly List<ManagerSalary> _salaries = [];

    private PayrollMonth()
    {
    }

    private PayrollMonth(PayrollPeriod period, DateTimeOffset now)
    {
        Id = PayrollMonthId.New(now);
        Period = period;
        WorkDays = period.DefaultWorkDays;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public PayrollMonthId Id { get; private set; }
    public PayrollPeriod Period { get; private set; }
    public int WorkDays { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public int Version { get; private set; }
    public IReadOnlyList<ManagerSalary> Salaries => _salaries;

    public static PayrollMonth Create(PayrollPeriod period, DateTimeOffset now) => new(period, now);

    /// <summary>
    /// Working days of the month and the days each named manager worked (R-03); true when anything differed. A paid manager
    /// keeps the days of the payout.
    /// </summary>
    public DomainResult<bool> SetDays(int workDays, IReadOnlyDictionary<UserId, int?> workedDays, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(workedDays);
        if (workDays < 1 || workDays > Period.Days) return SalaryErrors.WorkDays;
        if (workedDays.Keys.Any(x => Find(x) is { IsPaid: true })) return PayrollMonthErrors.DaysFrozen;
        var after = _salaries.Where(x => !x.IsPaid && !workedDays.ContainsKey(x.UserId)).Select(x => x.WorkedDays)
            .Concat(workedDays.Values);
        if (after.Any(x => SalaryDays.Create(workDays, x).IsFailure)) return SalaryErrors.WorkedDays;

        var before = WorkDays;
        var changes = workedDays.Where(x => x.Value is not null || Find(x.Key) is not null)
            .Select(x => (Salary: FindOrAdd(x.Key, now), x.Value))
            .Select(x => (x.Salary.UserId, From: x.Salary.WorkedDays, To: x.Value, Changed: x.Salary.SetWorkedDays(x.Value)))
            .Where(x => x.Changed).Select(x => new WorkedDaysChange(x.UserId, x.From, x.To)).ToArray();
        WorkDays = workDays;
        if (before == workDays && changes.Length == 0) return false;
        Touch(now);
        Raise(new SalaryDaysChanged(Period, before, workDays, changes));
        return true;
    }

    /// <summary>
    /// Pays the whole salary counted now (R-06): once per manager, not when the sum differs from the one the page showed.
    /// The payout keeps what it was counted from.
    /// </summary>
    public DomainResult<SalaryPayout> Pay(PayoutOrder order, DateTimeOffset now)
    {
        if (Find(order.UserId) is { IsPaid: true }) return PayrollMonthErrors.AlreadyPaid;
        if (order.Today < Period.FirstDay) return PayrollMonthErrors.NotStarted;
        if (order.PaidOn > order.Today) return PayrollMonthErrors.PaidInFuture;
        var days = SalaryDays.Create(WorkDays, Find(order.UserId)?.WorkedDays);
        if (days.IsFailure) return days.Error!;
        var salary = SalaryCalculation.Of(order.Rates, days.Value, order.Deals);
        if (salary.Amount != order.ExpectedAmount) return PayrollMonthErrors.Changed;
        if (salary.Amount <= 0) return PayrollMonthErrors.NothingToPay;

        var payout = new SalaryPayout(order, salary, now);
        FindOrAdd(order.UserId, now).Pay(payout);
        Touch(now);
        Raise(new SalaryPayoutRecorded(Period, payout.Id, payout.ManagerName, payout.Amount, payout.PaidOn, false));
        return payout;
    }

    /// <summary>«Скасувати виплату» (R-10): the manager's month is counted live again.</summary>
    public DomainResult CancelPayout(SalaryPayoutId id, DateTimeOffset now)
    {
        var salary = _salaries.FirstOrDefault(x => x.Payout?.Id == id);
        if (salary?.Payout is not { } payout) return PayrollMonthErrors.PayoutNotFound;
        salary.Unpay();
        Touch(now);
        Raise(new SalaryPayoutRecorded(Period, payout.Id, payout.ManagerName, payout.Amount, payout.PaidOn, true));
        return DomainResult.Success();
    }

    private ManagerSalary? Find(UserId userId) => _salaries.FirstOrDefault(x => x.UserId == userId);

    private ManagerSalary FindOrAdd(UserId userId, DateTimeOffset now)
    {
        if (Find(userId) is { } saved) return saved;
        var salary = new ManagerSalary(ManagerSalaryId.New(now), userId);
        _salaries.Add(salary);
        return salary;
    }

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }
}
