using Ardalis.Result;
using Microsoft.EntityFrameworkCore;
using static UnitTests.Deals.Application.DealsTestHarness;
using static UnitTests.Deals.Application.Editing.DealInputs;

namespace UnitTests.Deals.Application.Editing;

/// <summary>«Редагувати» a deal (DEAL-002 R-03; SC-04, SC-05).</summary>
public sealed class EditDealHandlerTests
{
    private static readonly Guid Client = Guid.Parse("0193a1b2-0000-7000-8000-0000000000bb");
    private static readonly Guid Other = Guid.Parse("0193a1b2-0000-7000-8000-0000000000cc");
    private DealsTestHarness _harness = null!;

    [SetUp]
    public void SetUp()
    {
        _harness = new DealsTestHarness();
        _harness.ActiveCustomers.Active[Client] = "ТОВ «Брев»";
        _harness.ActiveCustomers.Active[Other] = "ФОП Коваль";
    }

    [TearDown]
    public void TearDown() => _harness.Dispose();

    private async Task<Guid> CreatedAsync() =>
        (await _harness.CreateAsync(Input(Client, lines: [Line()]))).Value.Id;

    [Test]
    public async Task Fields_and_lines_are_replaced_and_the_version_goes_up()
    {
        var id = await CreatedAsync();
        _harness.Time.Advance(TimeSpan.FromHours(1));

        var result = await _harness.EditAsync(id, 0, Input(Other, stage: "Оплачено", lines: [Line("Жилет", 3m, 10m)]));

        Assert.That(result.IsSuccess, Is.True, string.Join(' ', result.Errors));
        Assert.Multiple(() =>
        {
            Assert.That((result.Value.CustomerId, result.Value.CustomerName), Is.EqualTo(((Guid?)Other, "ФОП Коваль")));
            Assert.That(result.Value.StageName, Is.EqualTo("Оплачено"));
            Assert.That(result.Value.Lines.Single().Title, Is.EqualTo("Жилет"));
            Assert.That(result.Value.Total, Is.EqualTo(30m));
            Assert.That(result.Value.Version, Is.EqualTo(1));
            Assert.That(result.Value.OpenedAt, Is.EqualTo(Now), "no date keeps the saved one");
        });
        await using var db = _harness.NewContext();
        Assert.That(await db.Set<global::Deals.Domain.Deals.DealLine>().CountAsync(), Is.EqualTo(1), "old lines are deleted");
    }

    [Test]
    public async Task A_stale_version_is_a_conflict_and_nothing_changes()
    {
        var id = await CreatedAsync();
        await _harness.EditAsync(id, 0, Input(Client, stage: "Перший"));

        var second = await _harness.EditAsync(id, 0, Input(Client, stage: "Другий"));

        Assert.That(second.Status, Is.EqualTo(ResultStatus.Conflict));
        await using var db = _harness.NewContext();
        Assert.That((await db.Deals.SingleAsync()).StageName, Is.EqualTo("Перший"));
    }

    [Test]
    public async Task The_same_data_writes_nothing()
    {
        var id = await CreatedAsync();

        var result = await _harness.EditAsync(id, 0, Input(Client, lines: [Line()]));

        Assert.That(result.Value.Version, Is.Zero);
    }

    [Test]
    public async Task An_unknown_deal_or_inactive_client_is_not_found_and_a_linked_deal_keeps_a_client()
    {
        var id = await CreatedAsync();
        Assert.Multiple(async () =>
        {
            Assert.That((await _harness.EditAsync(Guid.NewGuid(), 0, Input(Client))).Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That((await _harness.EditAsync(id, 0, Input(Guid.NewGuid()))).Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That((await _harness.EditAsync(id, 0, Input(null))).Status, Is.EqualTo(ResultStatus.Invalid));
        });
    }

    [Test]
    public async Task An_imported_deal_without_a_found_client_is_edited_and_keeps_the_name()
    {
        KeepinCrmReturns(Agreement(1, clientId: "404", clientName: "Клієнт з KeepinCRM"));
        await _harness.ImportAsync();
        await using var read = _harness.NewContext();
        var deal = await read.Deals.AsNoTracking().SingleAsync();

        var result = await _harness.EditAsync(deal.Id.Value, deal.Version, Input(null, stage: "Змінено"));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True, string.Join(' ', result.Errors));
            Assert.That(result.Value.CustomerName, Is.EqualTo("Клієнт з KeepinCRM"));
            Assert.That(result.Value.KeepinCrmAgreementId, Is.EqualTo(1));
            Assert.That(result.Value.ChangedInBrevi, Is.True);
        });
    }

    private void KeepinCrmReturns(params global::Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source.KeepinCrmAgreement[] agreements) =>
        _harness.KeepinCrmReturns(agreements);
}
