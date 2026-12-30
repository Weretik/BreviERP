namespace Correspondence.Domain.Mailboxes;

/// <summary>Rules of a mailbox (MAIL-001 R-10); messages are shown as they are.</summary>
public static class MailboxErrors
{
    public static Error OwnerRequired { get; } =
        Error.Validation("Correspondence.Mailbox.Owner.Required", "Пошту може підключити лише користувач Brevi.");

    public static Error TokenRequired { get; } =
        Error.Validation("Correspondence.Mailbox.Token.Required", "Google не видав постійний доступ до пошти.");

    public static Error AddressTaken { get; } =
        Error.Conflict("Correspondence.Mailbox.Address.Taken", "Цю пошту вже підключив інший користувач.");

    public static Error AnotherConnected { get; } = Error.Conflict("Correspondence.Mailbox.Another.Connected",
        "У вас уже підключено іншу пошту. Спочатку відключіть її.");
}
