namespace Deals.Domain.Deals;

/// <summary>Rules of «Угоди» (DEAL-001); codes are stable, messages are shown as they are.</summary>
public static class DealErrors
{
    public static Error TitleRequired { get; } =
        Error.Validation("Deals.Deal.Title.Required", "Угода має мати назву.", "title");

    public static Error TitleTooLong { get; } = Error.Validation("Deals.Deal.Title.TooLong",
        $"Назва угоди може мати до {Deal.TitleMaxLength} символів.", "title");

    public static Error NameTooLong { get; } = Error.Validation("Deals.Deal.Name.TooLong",
        $"Ім'я клієнта, відповідального, воронки чи етапу може мати до {Deal.NameMaxLength} символів.");

    public static Error CurrencyInvalid { get; } = Error.Validation("Deals.Deal.Currency.Invalid",
        "Валюта угоди має бути кодом із трьох латинських літер, наприклад UAH.", "currency");

    public static Error LineTitleRequired { get; } =
        Error.Validation("Deals.Line.Title.Required", "Рядок угоди має мати назву.", "lines");

    public static Error LineTitleTooLong { get; } = Error.Validation("Deals.Line.Title.TooLong",
        $"Назва рядка угоди може мати до {DealLine.TitleMaxLength} символів.", "lines");

    public static Error LineQuantityNegative { get; } = Error.Validation("Deals.Line.Quantity.Negative",
        "Кількість у рядку угоди не може бути від'ємною.", "lines");

    public static Error TooManyLines { get; } = Error.Validation("Deals.Line.TooMany",
        $"Угода може мати до {Deal.MaxLines} рядків.", "lines");

    public static Error LinePriceNegative { get; } = Error.Validation("Deals.Line.Price.Negative",
        "Ціна в рядку угоди не може бути від'ємною.", "lines");

    public static Error TotalNegative { get; } =
        Error.Validation("Deals.Deal.Total.Negative", "Сума угоди не може бути від'ємною.", "total");

    public static Error CustomerRequired { get; } =
        Error.Validation("Deals.Deal.Customer.Required", "Оберіть клієнта.", "customerId");

    public static Error CustomerNotFound { get; } = Error.NotFound("Deals.Deal.Customer.NotFound",
        "Клієнта не знайдено або він неактивний. Оберіть іншого клієнта.");

    public static Error LegalEntityNotFound { get; } = Error.NotFound("Deals.Deal.LegalEntity.NotFound",
        "Юрособу не знайдено в картці цього клієнта. Оберіть іншу.");

    public static Error ClosedBeforeOpened { get; } = Error.Validation("Deals.Deal.ClosedAt.BeforeOpened",
        "Дата закриття угоди не може бути раніше дати відкриття.", "closedAt");

    public static Error PrepaidInFuture { get; } = Error.Validation("Deals.Deal.PrepaidOn.InFuture",
        "Дата передоплати не може бути в майбутньому.", "prepaidOn");

    public static Error Stale { get; } =
        Error.Conflict("Deals.Deal.Stale", "Угоду вже змінив хтось інший. Оновіть сторінку.");

    public static Error RetroBonusNegative { get; } = Error.Validation("Deals.Deal.RetroBonus.Negative",
        "Ретробонус не може бути від'ємним.", "retroBonus");

    public static Error RetroBonusAboveTotal { get; } = Error.Validation("Deals.Deal.RetroBonus.AboveTotal",
        "Ретробонус не може бути більшим за суму угоди.", "retroBonus");

    public static Error ResponsibleNotFound { get; } = Error.NotFound("Deals.Deal.Responsible.NotFound",
        "Відповідального не знайдено або він заблокований.");

    public static Error StageNotInList { get; } =
        Error.Validation("Deals.Deal.Stage.NotInList", "Оберіть етап зі списку.", "stageName");

    public static Error NotFound { get; } = Error.NotFound("Deals.Deal.NotFound", "Угоду не знайдено.");
}
