using Ardalis.Result;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Features.Customers.Commands.MergeCustomers;
using Counterparties.Application.Features.Customers.Queries.GetLeadHolder;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Counterparties.Customers.Leads;

/// <summary>A card takes a lead once (LEAD-003 R-03…R-06).</summary>
[NonParallelizable]
public sealed class AcceptLeadPersistenceTests : LeadCustomerFixture
{
    [Test]
    public async Task A_new_card_belongs_to_the_leads_manager_and_no_repeat_makes_a_second_one()
    {
        var lead = Lead(taxCode: "12345678", keepinId: 7);

        var created = await Accept(lead);
        var repeat = await Accept(lead);
        var again = await Accept(lead with { RequestId = Guid.NewGuid() });
        var elsewhere = await Accept(lead with { RequestId = Guid.NewGuid() }, await Card("Інша"));

        Assert.That(created.IsSuccess, Is.True, string.Join(",", created.Errors));
        await using var db = Context();
        Assert.Multiple(() =>
        {
            Assert.That((created.Value.DisplayName, created.Value.TaxIdentity, created.Value.OwnerId, created.Value.ResponsibleName),
                Is.EqualTo(("Ромашка", "12345678", 18, "Вадим")));
            Assert.That(created.Value.Contacts.Single().Channels.Select(x => x.Value), Is.EquivalentTo(new[] { "+380501112233", "info@site.ua" }));
            Assert.That(repeat.Value.PublicId, Is.EqualTo(created.Value.PublicId));
            Assert.That(again.Value.PublicId, Is.EqualTo(created.Value.PublicId));
            Assert.That(elsewhere.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(elsewhere.Errors.Single(), Does.Contain("«Ромашка»"));
            Assert.That(db.Customers.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public async Task Two_attempts_at_once_make_one_card()
    {
        var results = await Task.WhenAll(Accept(Lead()), Accept(Lead()));

        Assert.That(results.Select(x => x.Value.PublicId).Distinct().Count(), Is.EqualTo(1));
        await using var db = Context();
        Assert.That(await db.Customers.CountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task An_existing_card_keeps_its_responsible_and_gets_only_what_it_lacks()
    {
        var owned = await Card("ТОВ Ромашка", responsible: "Анастасія", channels: ("phone", "050 111 22 33"));
        var free = await Card("Сокіл");

        var kept = await Accept(Lead(), owned);
        var filled = await Accept(Lead(42), free);

        Assert.Multiple(() =>
        {
            Assert.That(kept.Value.ResponsibleName, Is.EqualTo("Анастасія"));
            Assert.That(kept.Value.DisplayName, Is.EqualTo("ТОВ Ромашка"));
            Assert.That(kept.Value.Contacts.SelectMany(x => x.Channels).Select(x => x.Value),
                Is.EquivalentTo(new[] { "050 111 22 33", "info@site.ua" }));
            Assert.That(filled.Value.ResponsibleName, Is.EqualTo("Вадим"));
        });
    }

    [Test]
    public async Task A_taken_tax_code_and_a_card_not_in_use_are_refused()
    {
        await Card("ТОВ Ромашка", "12345678");
        var archived = await Card("Стара", active: false);

        var taken = await Accept(Lead(taxCode: "12345678"));
        var unused = await Accept(Lead(), archived);

        Assert.That(taken.Status, Is.EqualTo(ResultStatus.Conflict));
        Assert.That(unused.Status, Is.EqualTo(ResultStatus.Conflict));
        await using var db = Context();
        Assert.That(await db.Customers.CountAsync(), Is.EqualTo(2));
    }

    [Test]
    public async Task A_merge_moves_the_lead_to_the_surviving_card()
    {
        var victim = (await Accept(Lead())).Value;
        var survivor = await Card("Головна");
        await using (var db = Context())
        {
            var merged = await new MergeCustomersHandler(new CustomerMutationStore(db)).Handle(new MergeCustomersCommand(survivor,
                victim.PublicId, 1, victim.Revision, "Дубль", Guid.NewGuid(), new CustomerActor(1, true)), default);
            Assert.That(merged.IsSuccess, Is.True, string.Join(",", merged.Errors));
        }

        await using var read = Context();
        var holder = await new GetLeadHolderHandler(new CustomerReadRepository(read)).Handle(new GetLeadHolderQuery(41), default);
        Assert.That(holder!.PublicId, Is.EqualTo(survivor));
    }
}
