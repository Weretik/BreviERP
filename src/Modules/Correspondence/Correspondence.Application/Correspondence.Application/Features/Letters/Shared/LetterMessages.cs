namespace Correspondence.Application.Features.Letters.Shared;

public static class LetterMessages
{
    public const string CardNotFound = "Картку не знайдено.";
    public const string CustomerNotFound = "Клієнта не знайдено або його закрито.";
    public const string LeadNotFound = "Лід не знайдено.";
    public const string FileNotFound = "Файл не знайдено.";
    public const string FileGone = "Цього листа вже немає в Gmail, тому файл відкрити не можна.";
    public const string MailboxOff = "Пошту, з якої прийшов лист, відключено. Файл відкриється після підключення.";
    public const string Concurrent = "Лист щойно змінив хтось інший. Оновіть сторінку.";
    public const string UnknownLetter = "Невідомий лист.";
}
