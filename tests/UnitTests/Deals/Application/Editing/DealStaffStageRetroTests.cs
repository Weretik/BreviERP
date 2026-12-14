using Ardalis.Result;
using Deals.Application.Abstractions.Identity;
using Microsoft.EntityFrameworkCore;
using static UnitTests.Deals.Application.DealsTestHarness;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Editing;

/// <summary>Retro bonus, stage from the list and responsible employee on create, edit and import (DEAL-003 R-01–R-05).</summary>
public sealed class DealStaffStageRetroTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-0000000000bb");
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.ActiveCustomers.Active[Client] = "ТОВ «Брев»";
        _harness.Staff.Active.Add(new DealStaffMember(5, "Олена Коваль"));
        _harness.Staff.Active.Add(new DealStaffMember(6, "Петро"));
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    [Test]
    public async Task A_new_deal_keeps_the_retro_bonus_the_salary_sum_and_the_employee()
    {
        var input = Input(Client, total: 10_000m) with { RetroBonus = 1_000m, ResponsibleUserId = 5 };

        var card = (await _harness.CreateAsync(input)).Value;

        Assert.Multiple(() =>
        {
            Assert.That((card.Total, card.RetroBonus, card.SalaryBase), Is.EqualTo((10_000m, 1_000m, 9_000m)));
            Assert.That((card.ResponsibleUserId, card.ResponsibleName), Is.EqualTo(((int?)5, "Олена Коваль")));
        });
    }

    [Test]
    public async Task A_bonus_above_the_sum_an_unknown_employee_and_a_typed_stage_are_refused()
    {
        var bonus = await _harness.CreateAsync(Input(Client, total: 100m) with { RetroBonus = 101m });
        var person = await _harness.CreateAsync(Input(Client) with { ResponsibleUserId = 99 });
        var stage = await _harness.CreateAsync(Input(Client, stage: "Своє"));

        Assert.Multiple(() =>
        {
            Assert.That(bonus.ValidationErrors.Single().ErrorMessage, Is.EqualTo("Ретробонус не може бути більшим за суму угоди."));
            Assert.That(person.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(person.Errors, Is.EqualTo(new[] { "Відповідального не знайдено або він заблокований." }));
            Assert.That(stage.ValidationErrors.Single().ErrorMessage, Is.EqualTo("Оберіть етап зі списку."));
        });
    }

    [Test]
    public async Task An_imported_deal_keeps_its_own_stage_and_its_unlinked_name_when_edited()
    {
        _harness.Customers.Customers["7"] = new(Client, "ТОВ «Брев»");
        _harness.KeepinCrmReturns(Agreement(1, stage: "Старий етап") with { ResponsibleName = "Ганна" });
        await _harness.ImportAsync();
        await using var read = _harness.NewContext();
        var deal = await read.Deals.AsNoTracking().SingleAsync();

        var edited = await _harness.EditAsync(deal.Id.Value, deal.Version,
            Input(Client, title: "Нова назва", stage: "Старий етап"));

        Assert.Multiple(() =>
        {
            Assert.That(edited.IsSuccess, Is.True, string.Join(' ', edited.Errors));
            Assert.That(edited.Value.StageName, Is.EqualTo("Старий етап"));
            Assert.That((edited.Value.ResponsibleUserId, edited.Value.ResponsibleName), Is.EqualTo(((int?)null, "Ганна")));
        });
    }

    [Test]
    public async Task No_employee_clears_a_linked_one_and_the_same_one_keeps_the_saved_name()
    {
        var id = (await _harness.CreateAsync(Input(Client) with { ResponsibleUserId = 5 })).Value.Id;
        _harness.Staff.Active.Clear();

        var same = await _harness.EditAsync(id, 0, Input(Client, title: "Інша") with { ResponsibleUserId = 5 });
        var none = await _harness.EditAsync(id, same.Value.Version, Input(Client, title: "Інша"));

        Assert.Multiple(() =>
        {
            Assert.That(same.Value.ResponsibleName, Is.EqualTo("Олена Коваль"));
            Assert.That((none.Value.ResponsibleUserId, none.Value.ResponsibleName), Is.EqualTo(((int?)null, (string?)null)));
        });
    }

    [Test]
    public async Task The_import_links_the_employee_of_the_same_name_and_adds_new_stages()
    {
        _harness.KeepinCrmReturns(Agreement(1, stage: "Узгодження") with { ResponsibleName = "  олена   коваль " },
            Agreement(2, stage: "нове") with { ResponsibleName = "Невідома" });

        await _harness.ImportAsync();

        await using var db = _harness.NewContext();
        var deals = await db.Deals.AsNoTracking().OrderBy(x => x.KeepinCrmAgreementId).ToListAsync();
        var stages = await db.DealStages.AsNoTracking().OrderBy(x => x.Position).Select(x => x.Name).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(deals[0].ResponsibleUserId?.Value, Is.EqualTo(5));
            Assert.That(deals[1].ResponsibleUserId, Is.Null);
            Assert.That(deals[1].ResponsibleName, Is.EqualTo("Невідома"));
            // «нове» is «Нове» with case ignored, so only «Узгодження» is new.
            Assert.That(stages, Is.EqualTo(Stages.Append("Узгодження")));
        });
    }
}
