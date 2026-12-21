using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Activity.EventHandlers;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Aliases;
using Counterparties.Domain.Customers.History;

namespace UnitTests.Counterparties.Customers.Names;

/// <summary>Alternative names of a client card (CP-004 R-02, R-06).</summary>
[TestFixture]
public sealed class CustomerAliasRulesTests
{
    private static readonly ChangeAuthor Author = ChangeAuthor.Staff(new UserId(1));
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly Customer _customer = Customer.Create("organization", "Папір-Мал", null, null, new UserId(1)).Value;

    [Test, Order(1)]
    public void A_name_is_added_changed_and_removed_with_history_lines()
    {
        var alias = _customer.SaveAlias(Author, _customer.Revision, null, " Папір Продакт ", Now).Value;
        Assert.That(alias.Name, Is.EqualTo("Папір Продакт"));

        _customer.SaveAlias(Author, _customer.Revision, alias.Id, "Paper Product", Now);
        _customer.RemoveAlias(Author, _customer.Revision, alias.Id, Now).ThrowIfFailure();

        Assert.That(_customer.Aliases, Is.Empty);
        Assert.That(_customer.RecordedChanges.Skip(1).Select(x => x.Action), Is.EqualTo(new[]
        {
            CustomerChangeActions.AliasAdded, CustomerChangeActions.AliasChanged, CustomerChangeActions.AliasRemoved,
        }));
    }

    [Test, Order(2)]
    public void The_cards_own_name_a_repeat_an_empty_name_and_an_unknown_id_are_refused()
    {
        _customer.SaveAlias(Author, _customer.Revision, null, "Папір", Now);

        string Refused(string? name, CustomerAliasId? id = null) =>
            _customer.SaveAlias(Author, _customer.Revision, id, name, Now).Error!.Code;

        Assert.Multiple(() =>
        {
            Assert.That(Refused("папір-мал"), Is.EqualTo("Counterparties.Alias.Duplicate"));
            Assert.That(Refused("ПАПІР"), Is.EqualTo("Counterparties.Alias.Duplicate"));
            Assert.That(Refused(" "), Is.EqualTo("crm.customer_required"));
            Assert.That(Refused("Нова", CustomerAliasId.New(Now)), Is.EqualTo("Counterparties.Alias.NotFound"));
        });
    }

    [Test, Order(3)]
    public void The_change_is_listed_in_the_activity_log()
    {
        _customer.SaveLegalEntity(Author, _customer.Revision, null, "ТОВ «Папір»", null, null, null, false, Now);

        var entry = new CustomerActivity().Describe(((IHasDomainEvents)_customer).DomainEvents.Last());

        Assert.That(entry!.Summary, Is.EqualTo("Додано юрособу: ТОВ «Папір»"));
    }
}
