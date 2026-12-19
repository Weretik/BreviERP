using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Files;
using Counterparties.Domain.Customers.History;

namespace UnitTests.Counterparties.Customers.Files;

/// <summary>Files of a client card change only through the client root and write the card's history (CP-003).</summary>
[TestFixture]
public sealed class CustomerFileRulesTests
{
    private static readonly ChangeAuthor Manager = ChangeAuthor.Staff(new UserId(7));
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1)).Value;

    private static CustomerFile Add(Customer customer, string name = "договір.pdf", long bytes = 2_000_000) =>
        customer.AddFile(Manager, name, "application/pdf", bytes, $"/counterparties/customers/{Guid.NewGuid():N}.pdf", Now).Value;

    [Test]
    public void Adding_a_file_keeps_its_name_size_author_and_time_and_writes_a_history_line()
    {
        var customer = NewCustomer();
        var revision = customer.Revision;

        var file = Add(customer);

        var line = customer.RecordedChanges.Last();
        Assert.Multiple(() =>
        {
            Assert.That((file.Name, file.ContentType, file.Bytes, file.UploadedBy, file.UploadedAt, file.DeletedAt),
                Is.EqualTo(("договір.pdf", "application/pdf", 2_000_000L, new UserId(7), Now, (DateTimeOffset?)null)));
            Assert.That(customer.ActiveFiles, Is.EqualTo(new[] { file }));
            Assert.That((line.Action, line.AuthorUserId, line.Subject),
                Is.EqualTo((CustomerChangeActions.FileAdded, (int?)7, "договір.pdf")));
            Assert.That(customer.Revision, Is.EqualTo(revision), "a file does not make an open edit form stale");
        });
    }

    [TestCase(0L)]
    [TestCase(CustomerFile.MaxBytes + 1)]
    public void An_empty_or_too_large_file_is_refused(long bytes)
    {
        var customer = NewCustomer();

        var added = customer.AddFile(Manager, "a.pdf", "application/pdf", bytes, "/k/a.pdf", Now);

        Assert.That((added.IsFailure, customer.ActiveFiles.Count), Is.EqualTo((true, 0)));
    }

    [Test]
    public void A_blank_name_is_refused()
    {
        var added = NewCustomer().AddFile(Manager, "  ", "application/pdf", 10, "/k/a.pdf", Now);

        Assert.That(added.IsFailure, Is.True);
    }

    [Test]
    public void The_file_after_the_limit_is_refused()
    {
        var customer = NewCustomer();
        for (var i = 0; i < Customer.MaxFiles; i++) Add(customer, $"{i}.pdf", 1);

        var added = customer.AddFile(Manager, "over.pdf", "application/pdf", 1, "/k/over.pdf", Now);

        Assert.That((added.IsFailure, added.Error!.Code), Is.EqualTo((true, "counterparties.files_too_many")));
    }

    [Test]
    public void Removing_a_file_marks_it_deleted_by_the_author_and_writes_a_history_line()
    {
        var customer = NewCustomer();
        var file = Add(customer);
        var later = Now.AddHours(1);

        var removed = customer.RemoveFile(Manager, file.PublicId, later);

        Assert.Multiple(() =>
        {
            Assert.That(removed.Value, Is.SameAs(file));
            Assert.That((file.DeletedAt, file.DeletedBy), Is.EqualTo(((DateTimeOffset?)later, (UserId?)new UserId(7))));
            Assert.That(customer.ActiveFiles, Is.Empty);
            Assert.That((customer.RecordedChanges.Last().Action, customer.RecordedChanges.Last().Subject),
                Is.EqualTo((CustomerChangeActions.FileRemoved, "договір.pdf")));
        });
    }

    [Test]
    public void Removing_an_unknown_or_deleted_file_is_not_found()
    {
        var customer = NewCustomer();
        var file = Add(customer);
        customer.RemoveFile(Manager, file.PublicId, Now);

        Assert.Multiple(() =>
        {
            Assert.That(customer.RemoveFile(Manager, file.PublicId, Now).Error!.Code, Is.EqualTo("counterparties.file_not_found"));
            Assert.That(customer.RemoveFile(Manager, Guid.NewGuid(), Now).Error!.Code, Is.EqualTo("counterparties.file_not_found"));
        });
    }

    [Test]
    public void Merging_moves_the_files_to_the_client_that_stays()
    {
        var survivor = NewCustomer();
        var victim = Customer.Create("organization", "ТОВ «Агро» (дубль)", null, null, new UserId(1)).Value;
        var file = Add(victim);

        var merged = survivor.MergeFrom(Manager, victim, survivor.Revision, victim.Revision);

        Assert.Multiple(() =>
        {
            Assert.That(merged.IsSuccess, Is.True);
            Assert.That(survivor.ActiveFiles, Is.EqualTo(new[] { file }));
            Assert.That(victim.ActiveFiles, Is.Empty);
            Assert.That(file.CustomerId, Is.EqualTo(survivor.Id));
        });
    }
}
