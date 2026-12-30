using ActivityLog.Contracts.Activity;
using ManagerPayroll.Domain.Months.Events;

namespace ManagerPayroll.Application.Features.Activity.EventHandlers;

/// <summary>How paid and cancelled salaries read in «Журнал дій» (MPAY-001 R-12).</summary>
public sealed class SalaryPayoutActivity : IActivityDescriber
{
    public const string Subject = "manager-payout";
    public const string SubjectTitle = "Зарплата менеджера";

    public ActivityDescription? Describe(object domainEvent) => domainEvent is SalaryPayoutRecorded e
        ? new ActivityDescription(e.Cancelled ? ActivityActions.Cancelled : ActivityActions.Created, Subject, SubjectTitle,
            e.PayoutId.Value.ToString(), $"{e.ManagerName}, {e.Period.FirstDay:MM.yyyy}",
            $"{(e.Cancelled ? "Виплату скасовано" : "Виплачено")}: {ActivityChanges.Number(e.Amount, "грн")}, дата {e.PaidOn:dd.MM.yyyy}",
            [], "ManagerPayroll")
        : null;
}
