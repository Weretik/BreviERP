namespace Correspondence.Domain.Letters;

/// <summary>Rules of a letter (MAIL-001 R-01, R-09); messages are shown as they are.</summary>
public static class LetterErrors
{
    public static Error AddressInvalid { get; } =
        Error.Validation("Correspondence.Letter.Address.Invalid", "Неправильна адреса пошти.", "address");

    public static Error SentAtRequired { get; } =
        Error.Validation("Correspondence.Letter.SentAt.Required", "Лист має мати дату.");

    public static Error GmailIdInvalid { get; } =
        Error.Validation("Correspondence.Letter.GmailId.Invalid", "Лист має мати номер у Gmail.");

    public static Error NotFound { get; } = Error.NotFound("Correspondence.Letter.NotFound", "Лист не знайдено.");

    public static Error AttachedNotHidden { get; } = Error.Conflict("Correspondence.Letter.Attached.NotHidden",
        "Лист уже прив'язано до картки. Спочатку поверніть його в нерозібрані.");
}
