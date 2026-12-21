using Counterparties.Domain.Customers.History;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Identifiers;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Features.Customers.Queries.GetCustomersByTaxIds;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;

namespace IntegrationTests.Counterparties.Customers;

/// <summary>Active clients by ЄДРПОУ/ІПН for the bank statement import of «Бухгалтерія» (ACC-001 stage 6).</summary>
[NonParallelizable]
public sealed class CustomerTaxIdLookupTests : CounterpartiesDatabaseFixture
{
    [Test]
    public async Task Only_active_clients_with_one_of_the_codes_are_found()
    {
        Guid wanted, entity;
        await using (var db = Context())
        {
            var first = Customer.Create("organization", "ТОВ «Агро»", null, "12345678", new UserId(1)).Value;
            var archived = Customer.Create("organization", "ФОП Старий", null, "87654321", new UserId(1)).Value;
            archived.Revise(ChangeAuthor.Staff(new UserId(1)), archived.Revision, archived.Kind, archived.DisplayName, null, "87654321", active: false);
            var other = Customer.Create("organization", "Інший код", null, "11112222", new UserId(1)).Value;
            db.Customers.AddRange(first, archived, other);
            await db.SaveChangesAsync();
            wanted = first.PublicId;
            entity = first.LegalEntities.Single().Id.Value;
        }

        await using var read = Context();
        var rows = await new GetCustomersByTaxIdsHandler(new CustomerReadRepository(read))
            .Handle(new GetCustomersByTaxIdsQuery(["12345678", "87654321", "99999999"]), default);

        Assert.That(rows, Is.EqualTo(new[]
        {
            new CustomerTaxIdMatch(wanted, "ТОВ «Агро»", true, entity, "ТОВ «Агро»", "12345678")
        }));
    }
}
