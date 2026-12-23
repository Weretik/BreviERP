using BuildingBlocks.Domain.Results;

namespace Production.Domain.Work;

/// <summary>Business rule errors of «Журнал робіт».</summary>
public static class ProductionWorkErrors
{
    public static Error QuantityOutOfRange() =>
        Error.Validation("production.work_quantity", $"Кількість — від 1 до {ProductionWork.MaxQuantity}.", "quantity");

    public static Error NoRate() =>
        Error.Conflict("production.work_no_rate",
            "У позиції немає розцінки пошиття. Вкажіть її в картці позиції перед обліком роботи.");

    public static Error OverPlanReason() =>
        Error.Validation("production.work_over_plan_reason", "Для роботи понад план оберіть причину.", "reason");

    public static Error AlreadyVoided() =>
        Error.Conflict("production.work_already_voided", "Цей запис уже скасовано.");

    /// <summary>«Залишилось пошити 4 шт. із 10. Більше — лише з позначкою «Робота понад кількість у позиції».»</summary>
    public static Error MoreThanLeft(ProductionWorkKind kind, int left, int quantity)
    {
        var (toDo, done) = kind == ProductionWorkKind.Cutting ? ("покроїти", "покроєно") : ("пошити", "пошито");
        const string more = "Більше — лише з позначкою «Робота понад кількість у позиції».";
        return Error.Conflict("production.work_more_than_left", left == 0
            ? $"Усі {quantity} шт. позиції вже {done}. {more}"
            : $"Залишилось {toDo} {left} шт. із {quantity}. {more}");
    }
}
