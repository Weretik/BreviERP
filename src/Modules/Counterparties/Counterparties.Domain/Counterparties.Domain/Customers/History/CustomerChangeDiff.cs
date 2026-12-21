using Counterparties.Domain.Customers.Contacts;
using Counterparties.Domain.Customers.LegalEntities;

namespace Counterparties.Domain.Customers.History;

/// <summary>The fields of a client or contact that differ, with the labels the card shows (CP-002 R-06).</summary>
internal static class CustomerChangeDiff
{
    public static IReadOnlyList<CustomerFieldChange> Details(CustomerSnapshot? before, CustomerSnapshot after)
    {
        var changes = new List<CustomerFieldChange>();
        Add(changes, "Тип", Kind(before?.Kind), Kind(after.Kind));
        Add(changes, "Назва", before?.DisplayName, after.DisplayName);
        Add(changes, "Юридична назва", before?.LegalName, after.LegalName);
        Add(changes, "ЄДРПОУ / ІПН", before?.TaxIdentity, after.TaxIdentity);
        Add(changes, "Вид діяльності", before?.ActivityType, after.ActivityType);
        Add(changes, "Кількість працівників", before?.EmployeeCount, after.EmployeeCount);
        Add(changes, "Відповідальний менеджер", before?.ResponsibleName, after.ResponsibleName);
        Add(changes, "Активний", Flag(before?.Active), Flag(after.Active));
        return changes;
    }

    public static IReadOnlyList<CustomerFieldChange> Contact(CustomerContactSnapshot? before, CustomerContactSnapshot after)
    {
        var changes = new List<CustomerFieldChange>();
        Add(changes, "Ім'я", before?.Name, after.Name);
        Add(changes, "Посада", before?.Position, after.Position);
        Add(changes, "Телефони", before?.Phones, after.Phones);
        Add(changes, "E-mail", before?.Emails, after.Emails);
        Add(changes, "Активний", Flag(before?.Active), Flag(after.Active));
        Add(changes, "Основний", Flag(before?.IsPrimary), Flag(after.IsPrimary));
        return changes;
    }

    public static IReadOnlyList<CustomerFieldChange> LegalEntity(LegalEntityDetails? before, bool? wasPrimary,
        LegalEntityDetails after, bool isPrimary)
    {
        var changes = Entity(before, after);
        Add(changes, "Основна", Flag(wasPrimary), Flag(isPrimary));
        return changes;
    }

    public static IReadOnlyList<CustomerFieldChange> RemovedLegalEntity(LegalEntityDetails before) => Entity(before, null);

    private static List<CustomerFieldChange> Entity(LegalEntityDetails? before, LegalEntityDetails? after)
    {
        var changes = new List<CustomerFieldChange>();
        Add(changes, "Назва", before?.Name, after?.Name);
        Add(changes, "ЄДРПОУ / ІПН", before?.TaxCode, after?.TaxCode);
        Add(changes, "IBAN", before?.Iban, after?.Iban);
        Add(changes, "Адреса", before?.Address, after?.Address);
        return changes;
    }

    private static void Add(List<CustomerFieldChange> changes, string field, string? from, string? to)
    {
        var before = string.IsNullOrWhiteSpace(from) ? null : from;
        var after = string.IsNullOrWhiteSpace(to) ? null : to;
        if (!string.Equals(before, after, StringComparison.Ordinal)) changes.Add(new CustomerFieldChange(field, before, after));
    }

    private static string? Kind(string? kind) => kind switch
    {
        null => null,
        "person" => "Фізична особа",
        _ => "Організація",
    };

    private static string? Flag(bool? value) => value switch
    {
        null => null,
        true => "так",
        false => "ні",
    };
}
