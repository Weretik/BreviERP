namespace ManagerPayroll.Application.Features.Payouts.Shared;

/// <summary>What «Бухгалтерія» does not take, said under the field of «Виплатити».</summary>
internal static class PayoutErrors
{
    public static Error Account { get; } = Error.Validation("ManagerPayroll.Payout.Account",
        "Рахунок не знайдено, він в архіві або не в гривні. Оберіть інший.", "accountId");

    public static Error Category { get; } = Error.Validation("ManagerPayroll.Payout.Category",
        "Категорію витрат не знайдено або вона в архіві. Оберіть іншу.", "categoryId");

    public static Error BeforeBooks(DateOnly from) => Error.Validation("ManagerPayroll.Payout.PaidOn",
        $"Поточний облік ведеться з {from:dd.MM.yyyy}; дата виплати раніша.", "paidOn");

    public static Error BeforeAccount(string name, DateOnly from) => Error.Validation("ManagerPayroll.Payout.PaidOn",
        $"Рахунок «{name}» ведеться з {from:dd.MM.yyyy}; дата виплати раніша.", "paidOn");
}
