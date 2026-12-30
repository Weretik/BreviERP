namespace ManagerPayroll.Domain.Months;

/// <summary>Rules of a salary month (MPAY-001 R-06, R-07); codes are stable, messages are shown as they are.</summary>
public static class PayrollMonthErrors
{
    public static Error AlreadyPaid { get; } = Error.Conflict("ManagerPayroll.Payout.AlreadyPaid",
        "Зарплату цьому менеджеру за місяць уже виплачено. Оновіть сторінку.");

    public static Error Changed { get; } = Error.Conflict("ManagerPayroll.Payout.Changed",
        "Розрахунок змінився, поки вікно було відкрите. Оновіть сторінку і перевірте суму.");

    public static Error NothingToPay { get; } =
        Error.Validation("ManagerPayroll.Payout.Nothing", "Немає що виплачувати: нараховано 0 грн.");

    public static Error PaidInFuture { get; } = Error.Validation("ManagerPayroll.Payout.PaidOn",
        "Дата виплати не може бути в майбутньому.", "paidOn");

    public static Error NotStarted { get; } =
        Error.Validation("ManagerPayroll.Payout.NotStarted", "Цей місяць ще не почався.");

    public static Error DaysFrozen { get; } = Error.Conflict("ManagerPayroll.Days.Frozen",
        "Зарплату вже виплачено, дні цього менеджера змінити не можна.");

    public static Error PayoutNotFound { get; } =
        Error.NotFound("ManagerPayroll.Payout.NotFound", "Виплату не знайдено.");

    public static Error Stale { get; } = Error.Conflict("ManagerPayroll.Month.Stale",
        "Місяць щойно змінив хтось інший. Оновіть сторінку.");
}
