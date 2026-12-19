using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;

namespace IntegrationTests.Counterparties.Customers;

/// <summary>What other modules stored for a card: the client and the clients merged into it (CARD-001 R-04).</summary>
[NonParallelizable]
public sealed class CustomerLinkKeysTests : CounterpartiesDatabaseFixture
{
    [Test]
    public async Task A_card_has_its_own_keys_and_those_of_clients_merged_into_it()
    {
        var admin = ChangeAuthor.Staff(new UserId(1));
        Customer survivor, victim, older;
        await using (var db = Context())
        {
            survivor = Customer.Create("organization", "ТД ЦУМ", null, null, new UserId(1)).Value;
            victim = Customer.Create("organization", " ТОВ «ТД ЦУМ» ", null, null, new UserId(1)).Value;
            older = Customer.Create("organization", "ЦУМ старий", null, null, new UserId(1)).Value;
            db.Customers.AddRange(survivor, victim, older);
            await db.SaveChangesAsync();
            Assert.That(victim.MergeFrom(admin, older, victim.Revision, older.Revision).IsSuccess, Is.True);
            await db.SaveChangesAsync();
            Assert.That(survivor.MergeFrom(admin, victim, survivor.Revision, victim.Revision).IsSuccess, Is.True);
            await db.SaveChangesAsync();
        }

        await using var read = Context();
        var handler = new GetCustomerLinkKeysHandler(new CustomerReadRepository(read));
        var keys = await handler.Handle(new GetCustomerLinkKeysQuery(survivor.PublicId), default);
        var merged = await handler.Handle(new GetCustomerLinkKeysQuery(victim.PublicId), default);

        Assert.Multiple(() =>
        {
            Assert.That(keys!.InternalIds, Is.EqualTo(new[] { survivor.Id.Value, victim.Id.Value, older.Id.Value }));
            Assert.That(keys.PublicIds, Is.EqualTo(new[] { survivor.PublicId, victim.PublicId, older.PublicId }));
            Assert.That(keys.Names, Is.EqualTo(new[] { "ТД ЦУМ", "ТОВ «ТД ЦУМ»", "ЦУМ старий" }));
            Assert.That(merged, Is.Null, "a merged card has no keys of its own");
        });
    }
}
