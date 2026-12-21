using Ardalis.Result;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Abstractions.Customers.Views;
using Counterparties.Application.Abstractions.Customers.Views.Names;
using Counterparties.Application.Features.Customers.Commands.CreateCustomer;
using Counterparties.Application.Features.Customers.Commands.MergeCustomers;
using Counterparties.Application.Features.Customers.Commands.RemoveLegalEntity;
using Counterparties.Application.Features.Customers.Commands.SaveCustomerAlias;
using Counterparties.Application.Features.Customers.Commands.SaveLegalEntity;
using Counterparties.Application.Features.Customers.Queries.GetCustomerLinkKeys;
using Counterparties.Application.Features.Customers.Queries.GetCustomerNames;
using Counterparties.Application.Features.Customers.Queries.GetCustomers;
using Counterparties.Application.Features.Customers.Shared.Inputs;
using Counterparties.Application.Features.Customers.Shared.Responsibles;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace IntegrationTests.Counterparties.Customers.Names;

/// <summary>«Юридичні особи та назви» of a card on PostgreSQL (CP-004 R-01…R-04).</summary>
[NonParallelizable]
public sealed class CustomerNameCommandsTests : CounterpartiesDatabaseFixture
{
    private static readonly CustomerActor Admin = new(1, true);
    private static readonly CustomerResponsibleChoice Responsibles = new(Mock.Of<ICustomerStaffLookup>());

    [Test]
    public async Task A_client_is_found_by_every_name_and_code_of_its_card_and_comes_once()
    {
        var card = await CreateAsync("Папір-Мал", "11112222");
        await EntityAsync(card, new LegalEntityInput("ТОВ «Папір Продакт»", "12345678", null, null, false));
        await AliasAsync(card, "Паперова фабрика");

        foreach (var search in new[] { "Папір-Мал", "продакт папір", "11112222", "12345678", "фабрика", "Папір" })
        {
            await using var db = Context();
            var found = await new GetCustomersHandler(new CustomerReadRepository(db))
                .Handle(new GetCustomersQuery(Admin, search, true, 1, 25), default);
            Assert.That(found.Value.Select(x => x.PublicId), Is.EqualTo(new[] { card }), search);
            Assert.That(found.PagedInfo.TotalRecords, Is.EqualTo(1), search);
        }
    }

    [Test]
    public async Task One_code_belongs_to_one_client_even_when_two_people_save_it_at_once()
    {
        var first = await CreateAsync("Перший", null);
        var second = await CreateAsync("Другий", null);
        var entity = new LegalEntityInput("ТОВ «Спільна»", "12345678", null, null, false);

        var results = await Task.WhenAll(TryEntityAsync(first, entity), TryEntityAsync(second, entity));

        Assert.That(results.Count(x => x.IsSuccess), Is.EqualTo(1));
        Assert.That(results.Single(x => !x.IsSuccess).Status, Is.EqualTo(ResultStatus.Conflict));
        await using var db = Context();
        Assert.That(await db.Customers.SumAsync(x => x.LegalEntities.Count(e => e.TaxCode == "12345678")), Is.EqualTo(1));
    }

    [Test]
    public async Task A_repeated_request_adds_the_entity_once_and_a_removed_one_leaves_the_card()
    {
        var card = await CreateAsync("Папір-Мал", "11112222");
        var request = Guid.NewGuid();
        var input = new LegalEntityInput("ТОВ «Папір Продакт»", "12345678", "UA213052990000026007000000001", "Київ", false);
        var revision = await RevisionAsync(card);

        Assert.That((await TryEntityAsync(card, input, request, revision)).IsSuccess, Is.True);
        Assert.That((await TryEntityAsync(card, input, request, revision)).IsSuccess, Is.True);
        var names = await NamesAsync(card);

        Assert.That(names.LegalEntities.Select(x => (x.Name, x.IsPrimary)),
            Is.EqualTo(new[] { ("Папір-Мал", true), ("ТОВ «Папір Продакт»", false) }));
        await using (var db = Context())
            Assert.That((await new RemoveLegalEntityHandler(new CustomerMutationStore(db), TimeProvider.System)
                .Handle(new RemoveLegalEntityCommand(card, names.LegalEntities[1].Id, await RevisionAsync(card), Guid.NewGuid(),
                    Admin), default)).IsSuccess, Is.True);
        Assert.That((await NamesAsync(card)).LegalEntities, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task A_name_two_cards_share_links_no_old_record_to_either()
    {
        var first = await CreateAsync("Папір-Мал", null);
        var second = await CreateAsync("ТД ЦУМ", null);
        await AliasAsync(first, "Спільна назва");
        await AliasAsync(first, "Паперова фабрика");
        await AliasAsync(second, "Спільна назва");

        await using var db = Context();
        var keys = await new GetCustomerLinkKeysHandler(new CustomerReadRepository(db))
            .Handle(new GetCustomerLinkKeysQuery(first), default);

        Assert.That(keys!.Names, Is.EquivalentTo(new[] { "Папір-Мал", "Паперова фабрика" }));
    }

    [Test]
    public async Task A_merge_moves_the_entities_and_the_name_of_the_merged_card()
    {
        var survivor = await CreateAsync("Папір-Мал", "11112222");
        var victim = await CreateAsync("Папір Продакт", "12345678");

        await using (var db = Context())
        {
            var merged = await new MergeCustomersHandler(new CustomerMutationStore(db)).Handle(new(survivor, victim,
                await RevisionAsync(survivor), await RevisionAsync(victim), "Один клієнт", Guid.NewGuid(), Admin), default);
            Assert.That(merged.IsSuccess, Is.True, string.Join("; ", merged.Errors));
        }

        var names = await NamesAsync(survivor);
        Assert.That(names.LegalEntities.Select(x => (x.TaxCode, x.IsPrimary)),
            Is.EqualTo(new[] { ("11112222", true), ((string?)"12345678", false) }));
        Assert.That(names.Aliases.Select(x => x.Name), Is.EqualTo(new[] { "Папір Продакт" }));
    }

    private async Task<Guid> CreateAsync(string name, string? code)
    {
        await using var db = Context();
        return (await new CreateCustomerHandler(new CustomerMutationStore(db), Responsibles)
            .Handle(new(new CustomerInput("organization", name, null, code, []), Guid.NewGuid(), Admin), default)).Value.PublicId;
    }

    private async Task<long> RevisionAsync(Guid card)
    {
        await using var db = Context();
        return await db.Customers.Where(x => x.PublicId == card).Select(x => x.Revision).SingleAsync();
    }

    private async Task<Result<CustomerDetail>> TryEntityAsync(Guid card, LegalEntityInput input, Guid? request = null,
        long? revision = null)
    {
        await using var db = Context();
        return await new SaveLegalEntityHandler(new CustomerMutationStore(db), TimeProvider.System)
            .Handle(new SaveLegalEntityCommand(card, null, input, revision ?? await RevisionAsync(card),
                request ?? Guid.NewGuid(), Admin), default);
    }

    private async Task EntityAsync(Guid card, LegalEntityInput input)
    {
        var saved = await TryEntityAsync(card, input);
        Assert.That(saved.IsSuccess, Is.True, string.Join("; ", saved.Errors));
    }

    private async Task AliasAsync(Guid card, string name)
    {
        await using var db = Context();
        var saved = await new SaveCustomerAliasHandler(new CustomerMutationStore(db), TimeProvider.System)
            .Handle(new SaveCustomerAliasCommand(card, null, name, await RevisionAsync(card), Guid.NewGuid(), Admin), default);
        Assert.That(saved.IsSuccess, Is.True, string.Join("; ", saved.Errors));
    }

    private async Task<CustomerNamesView> NamesAsync(Guid card)
    {
        await using var db = Context();
        return (await new GetCustomerNamesHandler(new CustomerReadRepository(db))
            .Handle(new GetCustomerNamesQuery(card), default)).Value;
    }
}
