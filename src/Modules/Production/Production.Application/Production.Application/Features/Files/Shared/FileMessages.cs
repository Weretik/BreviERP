namespace Production.Application.Features.Files.Shared;

internal static class FileMessages
{
    public const string Type = "Тип файлу: image або document.";
    public const string Search = "Пошук — не довше 200 символів.";
    public const string Page = "Сторінка починається з 1.";
    public const string PageSize = "На сторінці від 1 до 100 файлів.";
    public const string Id = "Вкажіть файл.";
    public const string NotFound = "Файл не знайдено або його можна відкрити лише за посиланням.";
    public const int MaxSearch = 200;
    public const int MaxPageSize = 100;
}
