using Correspondence.Domain.Letters.Enums;
using Correspondence.Domain.Letters.ValueObjects;

namespace UnitTests.Correspondence.Domain;

/// <summary>Letters of a mailbox for tests: received by default, sent through <see cref="Sent"/>.</summary>
internal static class LetterFactsBuilder
{
    public static readonly DateTimeOffset SentAt = new(2026, 12, 20, 9, 30, 0, TimeSpan.Zero);
    public static readonly HashSet<string> Own = ["vadym@brevi.test", "nastia@brevi.test"];

    public static LetterFacts Received(string gmailId, string from, string to = "vadym@brevi.test",
        string? messageId = null, DateTimeOffset? at = null, string subject = "Запит ціни") =>
        new(gmailId, messageId ?? $"<{gmailId}@mail.test>", at ?? SentAt, false, subject, "Добрий день", "Добрий день!",
            [new(ParticipantRole.From, from, "Клієнт"), new(ParticipantRole.To, to, null)], []);

    public static LetterFacts Sent(string gmailId, string from, string[] to, string? messageId = null,
        string[]? bcc = null, DateTimeOffset? at = null) =>
        new(gmailId, messageId ?? $"<{gmailId}@mail.test>", at ?? SentAt, true, "Комерційна пропозиція", "Надсилаємо",
            "Надсилаємо пропозицію.",
            [
                new(ParticipantRole.From, from, "Вадим"),
                .. to.Select(x => new ParticipantFacts(ParticipantRole.To, x, null)),
                .. (bcc ?? []).Select(x => new ParticipantFacts(ParticipantRole.Bcc, x, null))
            ], []);
}
