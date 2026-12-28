using BuildingBlocks.Domain.Results;

namespace Crm.Domain.Tasks.Errors;

/// <summary>Business rule errors of manager tasks.</summary>
public static class ManagerTaskErrors
{
    public static Error TitleRequired() => Error.Validation("Crm.Task.Title.Required", "Вкажіть назву завдання.", "title");

    public static Error TitleTooLong() => Error.Validation("Crm.Task.Title.TooLong",
        $"Назва до {ManagerTaskLimits.TitleMaxLength} символів.", "title");

    public static Error DescriptionTooLong() => Error.Validation("Crm.Task.Description.TooLong",
        $"Опис до {ManagerTaskLimits.DescriptionMaxLength} символів.", "description");

    public static Error DueRequired() => Error.Validation("Crm.Task.Due.Required", "Вкажіть строк завдання.", "dueAt");

    public static Error LeadNotFound() => Error.Validation("Crm.Task.Lead.NotFound", "Ліда не знайдено.", "leadId");

    public static Error NotOwn() => Error.Forbidden("Crm.Task.NotOwn",
        "Змінити тут можна лише завдання, яке ви поставили собі. Інші змінює «Завдання менеджерам».");
}
