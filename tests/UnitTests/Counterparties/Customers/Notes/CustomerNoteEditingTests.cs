using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;

namespace UnitTests.Counterparties.Customers.Notes;

/// <summary>«Редагувати» and «Видалити» a note (правка 19.12 п.3): through the root, with history, kept over the sync.</summary>
[TestFixture]
public sealed class CustomerNoteEditingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly ChangeAuthor Yulia = ChangeAuthor.Staff(new UserId(7));

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1), ChangeAuthor.KeepinCrm).Value;

    [Test]
    public void An_edited_note_keeps_its_date_and_author_and_the_history_keeps_both_texts()
    {
        var customer = NewCustomer();
        var note = customer.AddNote("Дзвонили", "Олена", Now.AddDays(-3)).Value;

        var edited = customer.EditNote(Yulia, note.PublicId, "  Дзвонили, чекають КП  ", "Юлія", Now);

        Assert.Multiple(() =>
        {
            Assert.That(edited.IsSuccess, Is.True);
            Assert.That((note.Text, note.WrittenAt, note.AuthorName, note.EditedAt, note.EditedByName),
                Is.EqualTo(("Дзвонили, чекають КП", (DateTimeOffset?)Now.AddDays(-3), "Олена", (DateTimeOffset?)Now,
                    "Юлія")));
            var line = customer.RecordedChanges.Last();
            Assert.That(line.Action, Is.EqualTo(CustomerChangeActions.NoteChanged));
            Assert.That(line.Changes.Single(), Is.EqualTo(new CustomerFieldChange("Нотатка", "Дзвонили",
                "Дзвонили, чекають КП")));
        });
    }

    [Test]
    public void An_empty_text_or_an_unknown_note_is_refused()
    {
        var customer = NewCustomer();
        var note = customer.AddNote("Дзвонили", "Олена", Now).Value;

        Assert.Multiple(() =>
        {
            Assert.That(customer.EditNote(Yulia, note.PublicId, "  ", "Юлія", Now).IsFailure, Is.True);
            Assert.That(customer.EditNote(Yulia, Guid.NewGuid(), "Текст", "Юлія", Now).Error!.Code,
                Is.EqualTo("crm.note_not_found"));
            Assert.That(note.Text, Is.EqualTo("Дзвонили"));
        });
    }

    [Test]
    public void A_deleted_note_leaves_the_card_and_the_history_keeps_its_text()
    {
        var customer = NewCustomer();
        var note = customer.AddNote("Помилкова нотатка", "Олена", Now).Value;

        var removed = customer.RemoveNote(Yulia, note.PublicId, "Юлія", Now);

        Assert.Multiple(() =>
        {
            Assert.That(removed.IsSuccess, Is.True);
            Assert.That(customer.ActiveNotes, Is.Empty);
            Assert.That((note.DeletedAt, note.DeletedByName), Is.EqualTo(((DateTimeOffset?)Now, "Юлія")));
            Assert.That(customer.RecordedChanges.Last().Action, Is.EqualTo(CustomerChangeActions.NoteRemoved));
            Assert.That(customer.RemoveNote(Yulia, note.PublicId, "Юлія", Now).IsFailure, Is.True,
                "a deleted note cannot be deleted or edited again");
        });
    }

    [Test]
    public void The_keepincrm_sync_neither_overwrites_an_edited_note_nor_brings_back_a_deleted_one()
    {
        var customer = NewCustomer();
        customer.KeepSourceNote("keepincrm:1:a", "Старий текст", Now.AddYears(-1), "Юлія");
        customer.KeepSourceNote("keepincrm:1:b", "Зайва нотатка", Now.AddYears(-1), "Юлія");
        var edited = customer.Notes.Single(x => x.SourceKey == "keepincrm:1:a");
        var deleted = customer.Notes.Single(x => x.SourceKey == "keepincrm:1:b");
        customer.EditNote(Yulia, edited.PublicId, "Виправлений текст", "Юлія", Now);
        customer.RemoveNote(Yulia, deleted.PublicId, "Юлія", Now);

        var again = customer.KeepSourceNote("keepincrm:1:a", "Старий текст", Now.AddYears(-1), "Юлія");
        var back = customer.KeepSourceNote("keepincrm:1:b", "Зайва нотатка", Now.AddYears(-1), "Юлія");

        Assert.Multiple(() =>
        {
            Assert.That((again.Value, back.Value), Is.EqualTo((false, false)));
            Assert.That(edited.Text, Is.EqualTo("Виправлений текст"));
            Assert.That(customer.ActiveNotes.Select(x => x.SourceKey), Is.EqualTo(new[] { "keepincrm:1:a" }));
        });
    }
}
