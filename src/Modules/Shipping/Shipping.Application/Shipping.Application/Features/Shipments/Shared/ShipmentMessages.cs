namespace Shipping.Application.Features.Shipments.Shared;

/// <summary>Answers of the shipment commands that are not domain rules.</summary>
public static class ShipmentMessages
{
    public const string CustomerNotFound = "Клієнта не знайдено.";
    public const string Concurrent = "Відправку щойно змінив хтось інший. Оновіть сторінку і спробуйте ще раз.";
    public const string NotConnected = "Нову пошту не підключено: немає API-ключа. Статуси ТТН не оновлюються.";
}
