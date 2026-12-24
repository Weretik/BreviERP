using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.Profile;
using Counterparties.Domain.Customers.Sources;

namespace UnitTests.Counterparties.Customers.Profile;

/// <summary>«Вид діяльності» and «Кількість працівників» of a client card (CP-002 R-09).</summary>
[TestFixture]
public sealed class CustomerProfileTests
{
    private static readonly ChangeAuthor Manager = ChangeAuthor.Staff(new UserId(7));

    private static Customer NewCustomer() =>
        Customer.Create("organization", "Папір-Мал ТОВ", null, null, new UserId(1), ChangeAuthor.KeepinCrm).Value;

    private static CustomerProfile Profile(string? activity, string? employees) =>
        CustomerProfile.Create(activity, employees).Value;

    [TestCase("40–100", "40–100")]
    [TestCase("40-100", "40-100")]
    [TestCase("  25 ", "25")]
    [TestCase("понад 500", "понад 500")]
    public void An_employee_count_keeps_a_number_or_a_range_as_written(string input, string expected) =>
        Assert.That(EmployeeCount.Create(input).Value!.Value.Value, Is.EqualTo(expected));

    [Test]
    public void An_empty_employee_count_is_none()
    {
        Assert.That(EmployeeCount.Create("  ").Value, Is.Null);
        Assert.That(EmployeeCount.Create(null).Value, Is.Null);
    }

    [TestCase("багато")]
    [TestCase("100–40")]
    public void An_employee_count_without_a_number_or_with_a_reversed_range_is_refused(string input) =>
        Assert.That(EmployeeCount.Create(input).Error!.Code, Is.EqualTo("crm.customer_employee_count_invalid"));

    [Test]
    public void A_long_activity_is_refused()
    {
        var result = CustomerProfile.Create(new string('а', CustomerProfile.ActivityMaxLength + 1), null);
        Assert.That(result.Error!.Code, Is.EqualTo("crm.customer_too_long"));
    }

    [Test]
    public void Revise_saves_the_profile_and_writes_both_fields_to_the_history()
    {
        var customer = NewCustomer();

        var revised = customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал ТОВ", null, null, true,
            Profile("Виробництво паперу та картону", "40–100"));

        Assert.Multiple(() =>
        {
            Assert.That(revised.IsSuccess, Is.True);
            Assert.That(customer.ActivityType, Is.EqualTo("Виробництво паперу та картону"));
            Assert.That(customer.EmployeeCount?.Value, Is.EqualTo("40–100"));
            var fields = customer.RecordedChanges.Last().Changes.Select(x => (x.Field, x.To)).ToArray();
            Assert.That(fields, Does.Contain(("Вид діяльності", (string?)"Виробництво паперу та картону")));
            Assert.That(fields, Does.Contain(("Кількість працівників", (string?)"40–100")));
        });
    }

    [Test]
    public void Revise_without_a_profile_keeps_it()
    {
        var customer = NewCustomer();
        customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал ТОВ", null, null, true, Profile("Друк", "10"));

        customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал", null, null, true);

        Assert.That((customer.ActivityType, customer.EmployeeCount?.Value), Is.EqualTo(("Друк", "10")));
    }

    [Test]
    public void The_profile_follows_KeepinCRM_until_somebody_changes_it_in_Brevi()
    {
        var customer = NewCustomer();
        Assert.That(customer.SyncProfile(Profile("Виробництво паперу", "40–100")).Value, Is.EqualTo(SourceSyncOutcome.Changed));
        Assert.That(customer.RecordedChanges.Last().AuthorUserId, Is.Null);
        var revision = customer.Revision;
        Assert.That(customer.SyncProfile(Profile("Виробництво паперу", "40–100")).Value, Is.EqualTo(SourceSyncOutcome.Unchanged));
        Assert.That(customer.Revision, Is.EqualTo(revision));
        Assert.That(customer.SyncProfile(Profile("Виробництво картону", "40–100")).Value, Is.EqualTo(SourceSyncOutcome.Changed));

        customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал ТОВ", null, null, true, Profile("Пакування", "40–100"));
        var outcome = customer.SyncProfile(Profile("Виробництво картону", "100–250")).Value;

        Assert.That((outcome, customer.ActivityType, customer.EmployeeCount?.Value),
            Is.EqualTo((SourceSyncOutcome.Changed, "Пакування", "100–250")));
    }

    [Test]
    public void A_profile_typed_in_Brevi_before_the_first_sync_is_kept()
    {
        var customer = NewCustomer();
        customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал ТОВ", null, null, true, Profile("Пакування", null));

        Assert.That(customer.SyncProfile(Profile("Виробництво картону", null)).Value, Is.EqualTo(SourceSyncOutcome.KeptBreviEdit));
        Assert.That(customer.ActivityType, Is.EqualTo("Пакування"));
    }

    [Test]
    public void An_activity_changed_in_Brevi_does_not_stop_the_employee_count_from_filling()
    {
        var customer = NewCustomer();
        customer.SyncProfile(Profile("Виробництво паперу", null));
        customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал ТОВ", null, null, true, Profile("Пакування", null));

        var outcome = customer.SyncProfile(Profile("Виробництво паперу", "40 - 100")).Value;

        Assert.That((outcome, customer.ActivityType, customer.EmployeeCount?.Value),
            Is.EqualTo((SourceSyncOutcome.Changed, "Пакування", "40 - 100")));
    }

    [TestCase("25")]
    [TestCase(null)]
    public void An_employee_count_changed_or_cleared_in_Brevi_is_kept(string? typed)
    {
        var customer = NewCustomer();
        customer.SyncProfile(Profile("Виробництво паперу", "10"));
        customer.Revise(Manager, customer.Revision, "organization", "Папір-Мал ТОВ", null, null, true,
            Profile("Виробництво паперу", typed));

        var outcome = customer.SyncProfile(Profile("Виробництво паперу", "40 - 100")).Value;

        Assert.That((outcome, customer.EmployeeCount?.Value), Is.EqualTo((SourceSyncOutcome.KeptBreviEdit, typed)));
    }

    [Test]
    public void An_empty_KeepinCRM_field_does_not_clear_a_filled_one()
    {
        var customer = NewCustomer();
        customer.SyncProfile(Profile("Виробництво паперу", "40 - 100"));

        customer.SyncProfile(Profile("Виробництво картону", null));
        customer.SyncProfile(Profile(null, "50"));

        Assert.That((customer.ActivityType, customer.EmployeeCount?.Value), Is.EqualTo(("Виробництво картону", "50")));
    }

    [Test]
    public void A_card_created_by_staff_keeps_the_fields_typed_then_and_fills_the_empty_one()
    {
        var customer = Customer.Create("organization", "ТОВ", null, null, new UserId(1), profile: Profile("Друк", null)).Value;

        customer.SyncProfile(Profile("Торгівля", "40 - 100"));

        Assert.That((customer.ActivityType, customer.EmployeeCount?.Value), Is.EqualTo(("Друк", "40 - 100")));
    }

    [Test]
    public void An_empty_KeepinCRM_profile_does_not_touch_an_empty_card()
    {
        var customer = NewCustomer();
        var revision = customer.Revision;

        Assert.That(customer.SyncProfile(Profile(null, null)).Value, Is.EqualTo(SourceSyncOutcome.Unchanged));
        Assert.That(customer.Revision, Is.EqualTo(revision));
    }
}
