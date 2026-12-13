using ActivityLog.Contracts.Actors;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory;
using Counterparties.Application.Features.Customers.Queries.GetCustomerNotes;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Counterparties.Infrastructure.Persistence.Repositories.CustomerTimeline;
using Counterparties.Application.Features.Customers.Queries.GetCustomerHistory.Views;

namespace IntegrationTests.Counterparties.Customers;

/// <summary>The card's change history and notes are stored with the client and read newest first (CP-002 R-06, R-07).</summary>
[NonParallelizable]
public sealed class CustomerHistoryPersistenceTests : CounterpartiesDatabaseFixture
{
    private sealed class Names : IActivityActorNames
    {
        public Task<string?> FindAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(userId == 7 ? "Анна Менеджер" : null);
    }

    [Test]
    public async Task History_lines_and_notes_are_read_newest_first_with_author_names_and_owner_scope()
    {
        Guid publicId;
        await using (var db = Context())
        {
            var customer = Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1)).Value;
            db.Customers.Add(customer);
            await db.SaveChangesAsync();
            customer.Revise(ChangeAuthor.Staff(new UserId(7)), customer.Revision, "organization", "ТОВ «Агро-Плюс»",
                null, null, true);
            customer.KeepSourceNote("keepincrm:1:comment", "Постійний клієнт", new DateTimeOffset(2021, 1, 1, 0, 0, 0, TimeSpan.Zero), null);
            await db.SaveChangesAsync();
            publicId = customer.PublicId;
        }

        await using var read = Context();
        var admin = new CustomerActor(1, IsAdmin: true);
        var history = await new GetCustomerHistoryHandler(new CustomerReadRepository(read),
                new CustomerHistoryReadRepository(read), new Names())
            .Handle(new GetCustomerHistoryQuery(publicId, admin), default);
        var notes = await new GetCustomerNotesHandler(new CustomerReadRepository(read), new CustomerNoteReadRepository(read))
            .Handle(new GetCustomerNotesQuery(publicId, admin), default);
        var stranger = await new GetCustomerHistoryHandler(new CustomerReadRepository(read),
                new CustomerHistoryReadRepository(read), new Names())
            .Handle(new GetCustomerHistoryQuery(publicId, new CustomerActor(9, IsAdmin: false)), default);

        Assert.Multiple(() =>
        {
            Assert.That(history.Value.Total, Is.EqualTo(2));
            var changed = history.Value.Items[0];
            Assert.That((changed.Action, changed.AuthorName), Is.EqualTo((CustomerChangeActions.Changed, "Анна Менеджер")));
            Assert.That(changed.Changes.Single(), Is.EqualTo(new CustomerChangeFieldView("Назва", "ТОВ «Агро»", "ТОВ «Агро-Плюс»")));
            Assert.That((history.Value.Items[1].Action, history.Value.Items[1].AuthorName),
                Is.EqualTo((CustomerChangeActions.Created, "Користувач #1")));
            Assert.That(notes.Value.Single().Text, Is.EqualTo("Постійний клієнт"));
            Assert.That(stranger.Status, Is.EqualTo(Ardalis.Result.ResultStatus.NotFound));
        });
    }
}
