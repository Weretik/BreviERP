using ActivityLog.Contracts.Activity;
using ManagerPayroll.Domain.Months.Events;

namespace ManagerPayroll.Application.Features.Activity.EventHandlers;

/// <summary>How changed days and rates read in «Журнал дій» (MPAY-001 R-12).</summary>
public sealed class PayrollSettingsActivity : IActivityDescriber
{
    public const string DaysSubject = "manager-payroll-days";
    public const string DaysTitle = "Дні для зарплати менеджерів";
    public const string RatesSubject = "manager-payroll-rates";
    public const string RatesTitle = "Ставки зарплати менеджерів";

    public ActivityDescription? Describe(object domainEvent) => domainEvent switch
    {
        SalaryDaysChanged e => Of(DaysSubject, DaysTitle, e.Period, e.Managers.Aggregate(
            new ActivityChanges().Add("Робочих днів у місяці", e.WorkDaysBefore, e.WorkDays),
            (changes, x) => changes.Add($"Відпрацьовано, менеджер #{x.UserId.Value}", Days(x.Before), Days(x.After)))),
        PayrollRatesChanged e => Of(RatesSubject, RatesTitle, e.From, new ActivityChanges()
            .Add("Відсоток", e.Before.CommissionPercent, e.After.CommissionPercent, "%")
            .Add("Фіксована частина", e.Before.FixedAmount, e.After.FixedAmount, "грн")),
        _ => null
    };

    private static string Days(int? days) => days is { } value ? ActivityChanges.Number(value)! : "весь місяць";

    private static ActivityDescription Of(string subject, string title, PayrollPeriod period, ActivityChanges changes) =>
        new(ActivityActions.Changed, subject, title, period.ToString(), $"{period.FirstDay:MM.yyyy}", null, changes.Items,
            "ManagerPayroll");
}
