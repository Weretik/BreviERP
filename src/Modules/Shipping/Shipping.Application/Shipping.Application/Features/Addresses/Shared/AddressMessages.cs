namespace Shipping.Application.Features.Addresses.Shared;

/// <summary>Answers of the address commands that are not domain rules.</summary>
public static class AddressMessages
{
    public const string CustomerNotFound = "Клієнта не знайдено.";
    public const string Concurrent = "Адреси клієнта щойно змінив хтось інший. Оновіть сторінку і спробуйте ще раз.";
}
