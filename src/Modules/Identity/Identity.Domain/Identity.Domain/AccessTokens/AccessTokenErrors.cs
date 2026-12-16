namespace Identity.Domain.AccessTokens;

/// <summary>Rules of personal access tokens (CLI-001); codes are stable, messages are shown as they are.</summary>
public static class AccessTokenErrors
{
    public static Error NameRequired { get; } =
        Error.Validation("Identity.AccessToken.Name.Required", "Вкажіть назву токена.", "name");

    public static Error NameTooLong { get; } = Error.Validation("Identity.AccessToken.Name.TooLong",
        $"Назва токена може мати до {AccessToken.NameMaxLength} символів.", "name");

    public static Error LifetimeInvalid { get; } = Error.Validation("Identity.AccessToken.Lifetime.Invalid",
        "Термін дії токена: 7, 30 або 90 днів.", "lifetimeDays");

    public static Error TooMany { get; } = Error.Conflict("Identity.AccessToken.TooMany",
        $"Можна мати до {AccessToken.MaxActivePerOwner} активних токенів. Відкличте зайвий.");

    public static Error NotFound { get; } =
        Error.NotFound("Identity.AccessToken.NotFound", "Токен не знайдено.");

    public static Error CliAccessDenied { get; } = Error.Forbidden("Identity.AccessToken.CliAccessDenied",
        "У вас немає доступу через CLI. Його вмикає директор у «Користувачі».");

    public static Error DirectorOnly { get; } = Error.Forbidden("Identity.AccessToken.DirectorOnly",
        "Токени інших людей бачить і відкликає лише директор.");

    public static Error HashInvalid { get; } =
        Error.Unexpected("Identity.AccessToken.Hash.Invalid", "Не вдалося створити токен.");

    public static Error PrefixInvalid { get; } =
        Error.Unexpected("Identity.AccessToken.Prefix.Invalid", "Не вдалося створити токен.");
}
