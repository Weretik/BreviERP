namespace Shipping.Domain.Shipments;

/// <summary>Rules of shipments (SHP-001 R-03, R-04); messages are shown as they are.</summary>
public static class ShipmentErrors
{
    public static Error WaybillInvalid { get; } = Error.Validation("Shipping.Shipment.Waybill.Invalid",
        "ТТН Нової пошти — 14 цифр, наприклад 20450123456789.", "waybillNumber");

    public static Error SentInFuture { get; } = Error.Validation("Shipping.Shipment.SentOn.Future",
        "Дата відправки не може бути в майбутньому.", "sentOn");

    public static Error SeatsInvalid { get; } = Error.Validation("Shipping.Shipment.Seats.Invalid",
        $"Кількість місць — від 1 до {ShipmentDetails.MaxSeats}.", "seats");

    public static Error CommentTooLong { get; } = Error.Validation("Shipping.Shipment.Comment.TooLong",
        $"Коментар — до {ShipmentDetails.CommentMaxLength} символів.", "comment");

    public static Error AddressRequired { get; } = Error.Validation("Shipping.Shipment.Address.Required",
        "Оберіть адресу доставки клієнта. Якщо її немає, спершу додайте адресу.", "addressId");

    public static Error LegalEntityNotFound { get; } = Error.NotFound("Shipping.Shipment.LegalEntity.NotFound",
        "Юрособу не знайдено в картці цього клієнта. Оберіть іншу.");

    public static Error WaybillTaken { get; } = Error.Conflict("Shipping.Shipment.Waybill.Taken",
        "Ця ТТН уже є в CRM. Перевірте номер.");

    public static Error Received { get; } = Error.Conflict("Shipping.Shipment.Received",
        "Відправку вже отримано, змінити її не можна.");

    public static Error NotFound { get; } = Error.NotFound("Shipping.Shipment.NotFound", "Відправку не знайдено.");
}
