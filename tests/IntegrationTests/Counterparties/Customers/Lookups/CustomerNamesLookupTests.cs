using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByNames;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;

namespace IntegrationTests.Counterparties.Customers;

/// <summary>The one client a company name means, for a record that has only the name (CARD-001).</summary>
[NonParallelizable]
public sealed class CustomerNamesLookupTests : CounterpartiesDatabaseFixture
{
    [Test]
    public async Task A_name_is_answered_only_when_one_active_card_has_it()
    {
        var admin = ChangeAuthor.Staff(new UserId(1));
        Guid dairy, survivor;
        await using (var db = Context())
        {
            var one = Customer.Create("organization", "Оржицький молокозавод ТОВ", null, null, new UserId(1)).Value;
            var kept = Customer.Create("organization", "ТД ЦУМ", null, null, new UserId(1)).Value;
            var merged = Customer.Create("organization", "ЦУМ старий", null, null, new UserId(1)).Value;
            var twin = Customer.Create("organization", "ТОВ Двійник", null, null, new UserId(1)).Value;
            var other = Customer.Create("organization", "Двійник", null, null, new UserId(1)).Value;
            var closed = Customer.Create("organization", "Закритий", null, null, new UserId(1)).Value;
            closed.Revise(admin, closed.Revision, closed.Kind, closed.DisplayName, null, null, active: false);
            db.Customers.AddRange(one, kept, merged, twin, other, closed);
            await db.SaveChangesAsync();
            Assert.That(kept.MergeFrom(admin, merged, kept.Revision, merged.Revision).IsSuccess, Is.True);
            await db.SaveChangesAsync();
            (dairy, survivor) = (one.PublicId, kept.PublicId);
        }

        await using var read = Context();
        var found = await new GetCustomersByNamesHandler(new CustomerReadRepository(read)).Handle(
            new GetCustomersByNamesQuery(["ТОВ „ОРЖИЦЬКИЙ МОЛОКОЗАВОД“", "ЦУМ старий", "Двійник", "Закритий", "Нема"]),
            default);

        Assert.That(found.OrderBy(x => x.Value.PublicId).Select(x => (x.Key, x.Value.PublicId)), Is.EquivalentTo(new[]
        {
            ("ТОВ „ОРЖИЦЬКИЙ МОЛОКОЗАВОД“", dairy),
            ("ЦУМ старий", survivor),
        }));
    }
}
