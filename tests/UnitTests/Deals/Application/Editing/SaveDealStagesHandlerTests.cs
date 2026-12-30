using BuildingBlocks.Domain.Identifiers.Orders;
using Deals.Domain.Deals;
using Microsoft.EntityFrameworkCore;
using static UnitTests.Deals.Application.DealsTestHarness;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Editing;

/// <summary>«Етапи угод» (DEAL-003 R-06; SC-02).</summary>
public sealed class SaveDealStagesHandlerTests
{
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp() => _harness = new DealsTestHarness();

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task The_list_is_replaced_in_order_and_a_new_stage_is_offered_at_once()
    {
        var client = Guid.NewGuid();
        _harness.ActiveCustomers.Active[client] = "Клієнт";
        var keptId = await StageIdAsync("В роботі");

        var saved = await _harness.SaveStagesAsync(" Узгодження макету ", "в роботі", "");
        var created = await _harness.CreateAsync(Input(client, stage: "Узгодження макету"));

        await using var db = _harness.NewContext();
        var rows = await db.DealStages.AsNoTracking().OrderBy(x => x.Position).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(saved.Value.Names, Is.EqualTo(new[] { "Узгодження макету", "в роботі" }));
            Assert.That(rows.Select(x => (x.Name, x.Position)), Is.EqualTo(new[] { ("Узгодження макету", 1), ("в роботі", 2) }));
            Assert.That(rows[1].Id.Value, Is.EqualTo(keptId), "the same stage keeps its row");
            Assert.That(created.IsSuccess, Is.True);
        });
    }

    [Test]
    public async Task A_stage_twice_is_refused_and_nothing_changes()
    {
        var result = await _harness.SaveStagesAsync("Нове", "НОВЕ");

        await using var db = _harness.NewContext();
        Assert.Multiple(() =>
        {
            Assert.That(result.ValidationErrors.Single().ErrorMessage, Is.EqualTo("Етапи не можуть повторюватися."));
            Assert.That(db.DealStages.Count(), Is.EqualTo(Stages.Length));
        });
    }

    [Test]
    public async Task Removing_a_stage_changes_no_deal()
    {
        var client = Guid.NewGuid();
        _harness.ActiveCustomers.Active[client] = "Клієнт";
        var id = (await _harness.CreateAsync(Input(client, stage: "Нове"))).Value.Id;

        await _harness.SaveStagesAsync("В роботі");

        await using var db = _harness.NewContext();
        Assert.That((await db.Deals.AsNoTracking().SingleAsync(x => x.Id == new DealId(id))).StageName, Is.EqualTo("Нове"));
    }

    private async Task<Guid> StageIdAsync(string name)
    {
        await using var db = _harness.NewContext();
        return (await db.DealStages.AsNoTracking().SingleAsync(x => x.Name == name)).Id.Value;
    }
}
