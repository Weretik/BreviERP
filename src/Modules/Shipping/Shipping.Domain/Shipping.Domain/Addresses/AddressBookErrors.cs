using Shipping.Domain.Addresses.Content;

namespace Shipping.Domain.Addresses;

/// <summary>Rules of delivery addresses (SHP-001 R-01, R-02); messages are shown as they are.</summary>
public static class AddressBookErrors
{
    public static Error KindInvalid { get; } =
        Error.Validation("Shipping.Address.Kind.Invalid", "Оберіть: відділення, поштомат або кур'єр.", "kind");

    public static Error CityInvalid { get; } = Error.Validation("Shipping.Address.City.Invalid",
        $"Вкажіть місто, до {AddressContent.CityMaxLength} символів.", "city");

    public static Error PointInvalid { get; } = Error.Validation("Shipping.Address.Point.Invalid",
        $"Вкажіть номер відділення або адресу, до {AddressContent.PointMaxLength} символів.", "point");

    public static Error RecipientInvalid { get; } = Error.Validation("Shipping.Address.Recipient.Invalid",
        $"Вкажіть отримувача, до {AddressContent.RecipientMaxLength} символів.", "recipientName");

    public static Error PhoneInvalid { get; } = Error.Validation("Shipping.Address.Phone.Invalid",
        "Телефон отримувача — український номер з 10 цифр, наприклад 067 123 45 67.", "recipientPhone");

    public static Error LabelTooLong { get; } = Error.Validation("Shipping.Address.Label.TooLong",
        $"Назва адреси — до {AddressContent.LabelMaxLength} символів.", "label");

    public static Error CommentTooLong { get; } = Error.Validation("Shipping.Address.Comment.TooLong",
        $"Коментар — до {AddressContent.CommentMaxLength} символів.", "comment");

    public static Error TooMany { get; } = Error.Conflict("Shipping.Address.TooMany",
        $"У клієнта може бути до {AddressBook.MaxAddresses} адрес. Видаліть непотрібну.");

    public static Error NotFound { get; } = Error.NotFound("Shipping.Address.NotFound", "Адресу не знайдено.");
}
