using BuildingBlocks.Domain.Results;

namespace Crm.Domain.Leads.Errors;

/// <summary>Business rule errors of leads.</summary>
public static class LeadErrors
{
    /// <summary>The leads tab cannot be read as leads (no header, too many rows, no «ID» or «Предприятие» column).</summary>
    public static Error SheetFormat(string message) => Error.Unexpected("crm.lead_sheet_format", message);

    public static Error Closed() => Error.Validation("Crm.Lead.Closed", "Робота з цим лідом завершена.");

    /// <summary>A Manager may only take a free lead for himself (R-14).</summary>
    public static Error OnlyForSelf() => Error.Forbidden("Crm.Lead.OnlyForSelf", "Менеджер може взяти лід лише собі.");

    public static Error ManagerNotFound() =>
        Error.Validation("Crm.Lead.Owner.NotFound", "Менеджера не знайдено або він заблокований.", "ownerUserId");

    public static Error ReleaseForbidden() =>
        Error.Forbidden("Crm.Lead.ReleaseForbidden", "Повернути чужий лід може лише директор або адміністратор.");

    public static Error TakenBy(string? owner) =>
        Error.Conflict("Crm.Lead.Taken", $"Цей лід уже взяв(ла) {owner ?? "інший менеджер"}.");

    public static Error CompanyRequired() =>
        Error.Validation("Crm.Lead.Company.Required", "Вкажіть назву підприємства.", "company");

    public static Error PhoneRequired() => Error.Validation("Crm.Lead.Phone.Required", "Вкажіть телефон.", "phone");

    /// <summary>A lead with the same company name key already exists (R-15); names it so the manager finds it.</summary>
    public static Error DuplicateCompany(string company, int? number) =>
        Error.Conflict("Crm.Lead.Company.Duplicate",
            number is { } n ? $"Лід «{company}» уже є (№ {n})." : $"Лід «{company}» уже є.");
}
