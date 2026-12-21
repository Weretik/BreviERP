using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;
using UnitTests.Counterparties.Customers.KeepinCrm.ClientSync;

namespace UnitTests.Counterparties.Customers.Profile;

/// <summary>«Відповідальний менеджер» of a client card (CP-002 R-10).</summary>
[TestFixture]
public sealed class CustomerResponsibleTests
{
    private static readonly ChangeAuthor Manager = ChangeAuthor.Staff(new UserId(7));
    private static readonly CustomerResponsibleChoice Choice = new(new KeepinCrmClientSyncFixture.StaffLookup());

    private static Customer NewCustomer() =>
        Customer.Create("organization", "Папір-Мал ТОВ", null, null, new UserId(1), ChangeAuthor.KeepinCrm).Value;

    private static CustomerResponsible Responsible(int? userId, string? name) =>
        CustomerResponsible.Create(userId is { } id ? new UserId(id) : null, name).Value;

    private static void Assign(Customer customer, CustomerResponsible responsible) =>
        Assert.That(customer.Revise(Manager, customer.Revision, customer.Kind, customer.DisplayName, customer.LegalName,
            customer.TaxIdentity, customer.Active, responsible: responsible).IsSuccess, Is.True);

    [Test]
    public void A_responsible_needs_a_staff_id_above_zero_and_a_name_for_an_account()
    {
        Assert.That(CustomerResponsible.Create(new UserId(0), "Олена").Error!.Code, Is.EqualTo("crm.customer_responsible_not_found"));
        Assert.That(CustomerResponsible.Create(new UserId(17), " ").Error!.Code, Is.EqualTo("crm.customer_responsible_not_found"));
        Assert.That(CustomerResponsible.Create(null, "  Олена   Коваль ").Value!.Name, Is.EqualTo("Олена Коваль"));
    }

    [Test]
    public void Choosing_a_responsible_writes_the_history_line_and_leaving_it_out_keeps_it()
    {
        var customer = NewCustomer();
        Assign(customer, Responsible(17, "Олена Коваль"));

        var line = customer.RecordedChanges.Last().Changes.Single();
        Assert.That((line.Field, line.From, line.To), Is.EqualTo(("Відповідальний менеджер", (string?)null, "Олена Коваль")));

        customer.Revise(Manager, customer.Revision, customer.Kind, "Папір-Мал", null, null, true);
        Assert.That((customer.ResponsibleUserId, customer.ResponsibleName), Is.EqualTo((new UserId(17), "Олена Коваль")));
    }

    [Test]
    public void The_sync_fills_an_empty_responsible_and_keeps_one_changed_in_Brevi()
    {
        var customer = NewCustomer();
        Assert.That(customer.SyncResponsible(Responsible(null, "Олена з KeepinCRM")).Value, Is.EqualTo(SourceSyncOutcome.Changed));
        Assert.That(customer.RecordedChanges.Last().AuthorUserId, Is.Null);

        Assign(customer, Responsible(18, "Анастасія Мельник"));
        Assert.That(customer.SyncResponsible(Responsible(17, "Олена Коваль")).Value, Is.EqualTo(SourceSyncOutcome.KeptBreviEdit));
        Assert.That(customer.ResponsibleName, Is.EqualTo("Анастасія Мельник"));
    }

    [Test]
    public async Task The_form_takes_only_an_active_staff_account()
    {
        var refused = await Choice.ResolveAsync(new CustomerResponsibleInput(99), NewCustomer(), CancellationToken.None);
        var chosen = await Choice.ResolveAsync(new CustomerResponsibleInput(18), NewCustomer(), CancellationToken.None);

        Assert.That(refused!.Error!.Code, Is.EqualTo("crm.customer_responsible_not_found"));
        Assert.That((chosen!.Value.UserId, chosen.Value.Name), Is.EqualTo((new UserId(18), "Анастасія Мельник")));
    }

    [Test]
    public async Task No_account_keeps_an_unmatched_KeepinCRM_name_and_clears_a_chosen_employee()
    {
        var unmatched = NewCustomer();
        unmatched.SyncResponsible(Responsible(null, "Хтось із KeepinCRM"));
        var chosen = NewCustomer();
        Assign(chosen, Responsible(17, "Олена Коваль"));

        Assert.That(await Choice.ResolveAsync(new CustomerResponsibleInput(null), unmatched, CancellationToken.None), Is.Null);
        Assert.That(await Choice.ResolveAsync(new CustomerResponsibleInput(17), chosen, CancellationToken.None), Is.Null);
        Assert.That(await Choice.ResolveAsync(null, chosen, CancellationToken.None), Is.Null);
        var cleared = await Choice.ResolveAsync(new CustomerResponsibleInput(null), chosen, CancellationToken.None);
        Assert.That(cleared!.Value, Is.EqualTo(CustomerResponsible.None));
    }
}
