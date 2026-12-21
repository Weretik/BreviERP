using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers.LegalEntities;

namespace UnitTests.Counterparties.Customers.Names;

/// <summary>Legal entities of a client card (CP-004 R-01, R-03, R-07).</summary>
[TestFixture]
public sealed class CustomerLegalEntityRulesTests
{
    private static readonly ChangeAuthor Author = ChangeAuthor.Staff(new UserId(1));
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static Customer NewCustomer(string? legalName = null, string? code = null, string name = "Папір-Мал") =>
        Customer.Create("organization", name, legalName, code, new UserId(1)).Value;

    private static DomainResult<CustomerLegalEntity> Add(Customer customer, string name, string? code = null,
        string? iban = null, bool primary = false) =>
        customer.SaveLegalEntity(Author, customer.Revision, null, name, code, iban, null, primary, Now);

    [Test]
    public void A_card_created_with_requisites_has_them_as_the_primary_entity()
    {
        var customer = NewCustomer("ТОВ «Папір-Мал»", "12345678");

        var entity = customer.LegalEntities.Single();
        Assert.Multiple(() =>
        {
            Assert.That(entity.IsPrimary, Is.True);
            Assert.That(entity.Name, Is.EqualTo("ТОВ «Папір-Мал»"));
            Assert.That(entity.TaxCode, Is.EqualTo("12345678"));
            Assert.That(NewCustomer().LegalEntities, Is.Empty);
        });
    }

    [Test]
    public void The_first_entity_is_primary_and_the_card_repeats_it()
    {
        var customer = NewCustomer();

        Assert.That(Add(customer, "ТОВ «Папір-Мал»", "1234 5678").Value.IsPrimary, Is.True);
        Assert.That(Add(customer, "ТОВ «Папір Продакт»", "87654321").Value.IsPrimary, Is.False);
        Assert.That((customer.LegalName, customer.TaxIdentity), Is.EqualTo(("ТОВ «Папір-Мал»", "12345678")));
    }

    [Test]
    public void Making_another_entity_primary_moves_the_mark_and_the_cards_fields()
    {
        var customer = NewCustomer("Перша", "12345678");
        var second = Add(customer, "Друга", "87654321").Value;

        var saved = customer.SaveLegalEntity(Author, customer.Revision, second.Id, "Друга", "87654321", null, null, true, Now);

        Assert.That(saved.IsSuccess, Is.True);
        Assert.That(customer.LegalEntities.Single(x => x.IsPrimary), Is.SameAs(second));
        Assert.That((customer.LegalName, customer.TaxIdentity), Is.EqualTo(("Друга", "87654321")));
        var line = customer.RecordedChanges.Last();
        Assert.That(line.Action, Is.EqualTo(CustomerChangeActions.LegalEntityChanged));
        Assert.That(line.Changes.Single(), Is.EqualTo(new CustomerFieldChange("Основна", "ні", "так")));
    }

    [Test]
    public void Removing_the_primary_entity_promotes_the_other_one_and_the_last_clears_the_card()
    {
        var customer = NewCustomer("Перша", "12345678");
        var second = Add(customer, "Друга", "87654321").Value;

        customer.RemoveLegalEntity(Author, customer.Revision, customer.LegalEntities.First().Id, Now).ThrowIfFailure();
        Assert.That(second.IsPrimary, Is.True);
        Assert.That(customer.TaxIdentity, Is.EqualTo("87654321"));

        customer.RemoveLegalEntity(Author, customer.Revision, second.Id, Now).ThrowIfFailure();
        Assert.That((customer.LegalName, customer.TaxIdentity), Is.EqualTo(((string?)null, (string?)null)));
        Assert.That(customer.RecordedChanges.Last().Action, Is.EqualTo(CustomerChangeActions.LegalEntityRemoved));
    }

    [Test]
    public void Editing_the_cards_own_fields_changes_only_the_primary_entity()
    {
        var customer = NewCustomer("Перша", "12345678");
        customer.SaveLegalEntity(Author, customer.Revision, customer.LegalEntities.Single().Id, "Перша", "12345678",
            "UA213223130000026007233566001", "Київ", true, Now);
        Add(customer, "Друга", "87654321");

        customer.Revise(Author, customer.Revision, "organization", "Папір", "Перша нова", "11111111", true).ThrowIfFailure();

        var primary = customer.LegalEntities.Single(x => x.IsPrimary);
        Assert.That((primary.Name, primary.TaxCode, primary.Address), Is.EqualTo(("Перша нова", "11111111", "Київ")));
        Assert.That(customer.LegalEntities.Single(x => !x.IsPrimary).TaxCode, Is.EqualTo("87654321"));
    }

    [TestCase("1234567")]
    [TestCase("123456789")]
    [TestCase("абвгдеєж")]
    public void A_wrong_code_is_refused(string code) =>
        Assert.That(Add(NewCustomer(), "Фірма", code).Error!.Code, Is.EqualTo("Counterparties.LegalEntity.TaxCodeInvalid"));

    [Test]
    public void A_wrong_iban_is_refused_and_a_spaced_one_is_kept_compact()
    {
        var customer = NewCustomer();
        Assert.That(Add(customer, "Фірма", iban: "UA123").Error!.Code, Is.EqualTo("Counterparties.LegalEntity.IbanInvalid"));
        Assert.That(Add(customer, "Фірма", iban: "ua21 3223 1300 0002 6007 2335 6600 1").Value.Iban,
            Is.EqualTo("UA213223130000026007233566001"));
    }

    [Test]
    public void An_old_code_stays_while_it_is_not_changed()
    {
        var customer = NewCustomer("Фірма", "UA-77 old");
        var id = customer.LegalEntities.Single().Id;

        Assert.That(customer.SaveLegalEntity(Author, customer.Revision, id, "Фірма 2", "UA-77 old", null, null, true, Now).IsSuccess, Is.True);
        Assert.That(customer.SaveLegalEntity(Author, customer.Revision, id, "Фірма 2", "UA-78", null, null, true, Now).IsFailure, Is.True);
    }

    [Test]
    public void The_same_firm_is_not_added_twice()
    {
        var customer = NewCustomer("Фірма", "12345678");
        Assert.That(Add(customer, "Інша назва", "12345678").Error!.Code, Is.EqualTo("Counterparties.LegalEntity.Duplicate"));
        Assert.That(Add(customer, "фірма").Error!.Code, Is.EqualTo("Counterparties.LegalEntity.Duplicate"));
        Assert.That(Add(customer, "Фірма", "87654321").IsSuccess, Is.True);
    }

    [Test]
    public void A_stale_revision_an_unknown_id_and_too_many_entities_are_refused()
    {
        var customer = NewCustomer();
        for (var i = 0; i < Customer.MaxLegalEntities; i++) Add(customer, $"Фірма {i}");

        Assert.That(Add(customer, "Зайва").Error!.Code, Is.EqualTo("Counterparties.LegalEntity.TooMany"));
        Assert.That(customer.RemoveLegalEntity(Author, 1, customer.LegalEntities.First().Id, Now).Error!.Code,
            Is.EqualTo("crm.customer_stale"));
        Assert.That(customer.RemoveLegalEntity(Author, customer.Revision, CustomerLegalEntityId.New(Now), Now).Error!.Code,
            Is.EqualTo("Counterparties.LegalEntity.NotFound"));
    }

    [Test]
    public void An_unchanged_save_writes_no_history_and_keeps_the_revision()
    {
        var customer = NewCustomer("Фірма", "12345678");
        var (revision, lines) = (customer.Revision, customer.RecordedChanges.Count);

        customer.SaveLegalEntity(Author, revision, customer.LegalEntities.Single().Id, "Фірма", "12345678", null, null, true, Now);

        Assert.That((customer.Revision, customer.RecordedChanges.Count), Is.EqualTo((revision, lines)));
    }

    [Test]
    public void A_merge_moves_the_entities_and_names_without_repeating_a_firm()
    {
        var survivor = NewCustomer("Папір-Мал ТОВ", "12345678");
        var victim = NewCustomer("Папір Продакт ТОВ", "87654321", "Папір Продакт");
        Add(victim, "Папір-Мал", "12345678");
        victim.SaveAlias(Author, victim.Revision, null, "Папір", Now);

        survivor.MergeFrom(Author, victim, survivor.Revision, victim.Revision).ThrowIfFailure();

        Assert.That(survivor.LegalEntities.Select(x => x.TaxCode), Is.EqualTo(new[] { "12345678", "87654321" }));
        Assert.That(survivor.LegalEntities.Single(x => x.IsPrimary).TaxCode, Is.EqualTo("12345678"));
        Assert.That(survivor.Aliases.Select(x => x.Name), Is.EqualTo(new[] { "Папір", "Папір Продакт" }));
    }

    [Test]
    public void A_card_without_requisites_takes_the_merged_cards_entity_as_primary()
    {
        var survivor = NewCustomer();
        var victim = NewCustomer("Папір Продакт ТОВ", "87654321", "Папір Продакт");

        survivor.MergeFrom(Author, victim, 1, 1).ThrowIfFailure();

        Assert.That(survivor.LegalEntities.Single().IsPrimary, Is.True);
        Assert.That(survivor.TaxIdentity, Is.EqualTo("87654321"));
    }
}
