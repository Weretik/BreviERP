using ActivityLog.Contracts.Activity;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;

namespace Counterparties.Application.Features.Activity.EventHandlers;

/// <summary>How client actions read in «Журнал дій» (ACT-001); the KeepinCRM sync is not listed.</summary>
public sealed class CustomerActivity : IActivityDescriber
{
    public const string Subject = "customer";

    public ActivityDescription? Describe(object domainEvent) => domainEvent switch
    {
        CustomerSaved { Before: null } e => Of(e.Customer, ActivityActions.Created, null, []),
        CustomerSaved e => Changes(e.Before!, e.Customer.Snapshot()) is { Any: true } changes
            ? Of(e.Customer, ActivityActions.Changed, null, changes.Items)
            : null,
        CustomerContactSaved e => Of(e.Customer, ActivityActions.Changed,
            (e.IsNew ? "Додано контакт: " : "Змінено контакт: ") + e.ContactName, []),
        CustomerFileChanged e => Of(e.Customer, ActivityActions.Changed,
            (e.Added ? "Додано файл: " : "Видалено файл: ") + e.FileName, []),
        CustomerNameChanged e => Of(e.Customer, ActivityActions.Changed, NameChange(e.Action) + e.Name, []),
        CustomersMerged e => Of(e.Survivor, ActivityActions.Changed, "Об'єднано з клієнтом «" + e.MergedName + "»", []),
        _ => null,
    };

    private static ActivityChanges Changes(CustomerSnapshot before, CustomerSnapshot after) => new ActivityChanges()
        .Add("Тип", Kind(before.Kind), Kind(after.Kind))
        .Add("Назва", before.DisplayName, after.DisplayName)
        .Add("Юридична назва", before.LegalName, after.LegalName)
        .Add("ЄДРПОУ / ІПН", before.TaxIdentity, after.TaxIdentity)
        .Add("Вид діяльності", before.ActivityType, after.ActivityType)
        .Add("Кількість працівників", before.EmployeeCount, after.EmployeeCount)
        .Add("Відповідальний менеджер", before.ResponsibleName, after.ResponsibleName)
        .Add("Активний", before.Active, after.Active);

    private static string NameChange(string action) => action switch
    {
        CustomerChangeActions.LegalEntityAdded => "Додано юрособу: ",
        CustomerChangeActions.LegalEntityChanged => "Змінено юрособу: ",
        CustomerChangeActions.LegalEntityRemoved => "Видалено юрособу: ",
        CustomerChangeActions.AliasAdded => "Додано назву: ",
        CustomerChangeActions.AliasChanged => "Змінено назву: ",
        _ => "Видалено назву: ",
    };

    private static string Kind(string kind) => kind == "person" ? "Фізична особа" : "Організація";

    private static ActivityDescription Of(Customer customer, string action, string? summary,
        IReadOnlyList<ActivityChangeItem> changes) =>
        new(action, Subject, "Клієнт", customer.PublicId.ToString(), customer.DisplayName, summary, changes, CounterpartiesModule.Name);
}
