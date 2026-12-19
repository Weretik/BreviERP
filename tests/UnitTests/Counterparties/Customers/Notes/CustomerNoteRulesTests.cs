using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;

namespace UnitTests.Counterparties.Customers.Notes;

/// <summary>«Додати нотатку» on a client card (19.12.2026): the root keeps the text, date and author.</summary>
[TestFixture]
public sealed class CustomerNoteRulesTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1), ChangeAuthor.KeepinCrm).Value;

    [Test]
    public void A_written_note_keeps_its_date_and_author_beside_the_old_ones_and_leaves_the_revision()
    {
        var customer = NewCustomer();
        customer.KeepSourceNote("keepincrm:1:note", "Стара нотатка", Now.AddYears(-1), "Юлія");
        var revision = customer.Revision;

        var added = customer.AddNote("  Дзвонили, чекають КП  ", "Олена Петренко", Now);

        Assert.Multiple(() =>
        {
            Assert.That(added.IsSuccess, Is.True);
            Assert.That(customer.Notes, Has.Count.EqualTo(2));
            Assert.That((added.Value.Text, added.Value.WrittenAt, added.Value.AuthorName, added.Value.SourceKey),
                Is.EqualTo(("Дзвонили, чекають КП", (DateTimeOffset?)Now, "Олена Петренко", (string?)null)));
            Assert.That(customer.Revision, Is.EqualTo(revision), "an open edit form is not made stale by a note");
        });
    }

    [Test]
    public void An_empty_note_is_refused()
    {
        var added = NewCustomer().AddNote("   ", "Олена", Now);

        Assert.That(added.IsFailure, Is.True);
    }
}
