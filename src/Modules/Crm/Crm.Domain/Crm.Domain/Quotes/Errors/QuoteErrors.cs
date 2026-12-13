using Crm.Domain.Quotes.Settings;
using BuildingBlocks.Domain.Results;

namespace Crm.Domain.Quotes.Errors;

/// <summary>Business rule errors of КП, their settings and introduction templates.</summary>
public static class QuoteErrors
{
    public static Error InternalNameRequired() =>
        Error.Validation("crm.quote_internal_name_required", "Вкажіть внутрішню назву клієнта або запиту.", "internalName");

    public static Error TooManyItems() =>
        Error.Conflict("crm.quote_too_many_items", "У КП вже максимум позицій.");

    public static Error NotIntroduction() =>
        Error.Conflict("crm.quote_not_introduction", "Сторінки знайомства є лише в «КП для знайомства».");

    public static Error CompanyNameRequired() =>
        Error.Validation("crm.quote_settings_company_required", "Вкажіть назву компанії.", "company.name");

    public static Error AdvantagesCount() =>
        Error.Validation("crm.quote_settings_advantages",
            $"Переваг у каталозі знайомства має бути рівно {QuoteSettingsLimits.AdvantagesCount}.", "introduction.advantages");

    public static Error StaffContactRepeated() =>
        Error.Validation("crm.quote_settings_staff_repeated", "Для кожного працівника — один контакт.", "staffContacts");

    public static Error DecorationKindUnknown() =>
        Error.Validation("crm.quote_decoration_kind", "Оберіть «Вишивка» або «Нанесення».", "decoration.kind");

    public static Error DecorationQuantity() =>
        Error.Validation("crm.quote_decoration_quantity",
            $"Кількість має бути від 1 до {QuoteLimits.MaxDecorationQuantity} шт.", "decoration.quantity");

    public static Error DecorationPrice() =>
        Error.Validation("crm.quote_decoration_price",
            "Ціна за 1 шт. має бути більше 0 і до 10 000 000 грн з двома знаками після коми.", "decoration.unitPrice");

    public static Error IncludedDecorationPrice() =>
        Error.Validation("crm.quote_included_decoration_price",
            "Вартість вишивки чи шовкографії на 1 виріб — від 0 до 10 000 000 грн з двома знаками після коми.",
            "included");

    public static Error IncludedDecorationNotAllowed() =>
        Error.Validation("crm.quote_included_decoration_not_allowed",
            "Вишивку чи шовкографію в ціну можна включити лише для виробу або товару.", "included");

    public static Error TemplateNameRequired() =>
        Error.Validation("crm.quote_template_name_required", "Вкажіть назву шаблону.", "name");
}
