using Ardalis.Result;
using Deals.Application.Abstractions.Counterparties;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application;

/// <summary>Which of the client's legal entities a deal is with (CP-004 R-05; SC-05).</summary>
public sealed class DealLegalEntityTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-0000000000bb");
    private static readonly Guid Other = Guid.Parse("0193a1b2-0000-7000-8000-0000000000cc");
    private static readonly Guid Entity = Guid.Parse("0193a1b2-0000-7000-8000-0000000000e1");
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.ActiveCustomers.Active[Client] = "Папір-Мал";
        _harness.ActiveCustomers.Active[Other] = "ФОП Коваль";
        _harness.ActiveCustomers.LegalEntities[Client] = [new DealLegalEntityMatch(Entity, "ТОВ «Папір Продакт»", "12345678")];
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task A_deal_keeps_the_name_and_code_the_entity_had_when_it_was_chosen()
    {
        var id = (await _harness.CreateAsync(Input(Client) with { LegalEntityId = Entity })).Value.Id;
        _harness.ActiveCustomers.LegalEntities[Client] = [new DealLegalEntityMatch(Entity, "Нова назва", "87654321")];

        var edited = await _harness.EditAsync(id, 0, Input(Client, stage: "Оплачено") with { LegalEntityId = Entity });

        Assert.That((edited.Value.LegalEntityId, edited.Value.LegalEntityName, edited.Value.LegalEntityTaxCode),
            Is.EqualTo(((Guid?)Entity, "ТОВ «Папір Продакт»", "12345678")));
    }

    [Test]
    public async Task A_removed_entity_stays_on_the_deal_until_another_is_chosen()
    {
        var id = (await _harness.CreateAsync(Input(Client) with { LegalEntityId = Entity })).Value.Id;
        _harness.ActiveCustomers.LegalEntities.Clear();

        var kept = await _harness.EditAsync(id, 0, Input(Client, stage: "Оплачено") with { LegalEntityId = Entity });
        var cleared = await _harness.EditAsync(id, 1, Input(Client, stage: "Оплачено"));

        Assert.That(kept.Value.LegalEntityName, Is.EqualTo("ТОВ «Папір Продакт»"));
        Assert.That((cleared.Value.LegalEntityId, cleared.Value.Version), Is.EqualTo(((Guid?)null, 2)));
    }

    [Test]
    public async Task An_entity_of_another_client_is_refused()
    {
        var created = await _harness.CreateAsync(Input(Other) with { LegalEntityId = Entity });
        var id = (await _harness.CreateAsync(Input(Client) with { LegalEntityId = Entity })).Value.Id;
        var moved = await _harness.EditAsync(id, 0, Input(Other) with { LegalEntityId = Entity });

        Assert.That((created.Status, moved.Status), Is.EqualTo((ResultStatus.NotFound, ResultStatus.NotFound)));
    }
}
