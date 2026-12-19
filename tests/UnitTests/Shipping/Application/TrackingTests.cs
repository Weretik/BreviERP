using Ardalis.Result;
using Shipping.Domain.Shipments.Tracking;
using static UnitTests.Shipping.Application.ShippingTestHarness;

namespace UnitTests.Shipping.Application;

/// <summary>Nova Poshta statuses: «Оновити статус» and «Статуси Нової пошти» (SHP-001 R-06, R-07).</summary>
public sealed class TrackingTests
{
    private ShippingTestHarness _h = null!;
    private Guid _address;

    [SetUp]
    public async Task SetUp()
    {
        _h = new ShippingTestHarness();
        _address = (await _h.AddAddressAsync(Client, Branch())).Value.Id;
    }

    [TearDown]
    public void TearDown() => _h.Dispose();

    [Test]
    public async Task Refresh_asks_with_the_recipient_phone_and_saves_the_status()
    {
        var id = (await _h.AddShipmentAsync(Client, Waybill(_address))).Value.Id;
        _h.NovaPoshta.Statuses["20450123456789"] =
            new WaybillStatus("7", "Прибув у відділення", new DateOnly(2026, 12, 20), null);

        var result = await _h.RefreshAsync(id);

        Assert.That(result.Value.State, Is.EqualTo("atBranch"));
        Assert.That(result.Value.StatusText, Is.EqualTo("Прибув у відділення"));
        Assert.That(result.Value.CheckedAt, Is.EqualTo(Now));
        Assert.That(_h.NovaPoshta.Asked.Single().Single().Phone, Is.EqualTo("380671234567"));
    }

    [Test]
    public async Task Without_a_key_refresh_is_unavailable_and_the_list_says_so()
    {
        var id = (await _h.AddShipmentAsync(Client, Waybill(_address))).Value.Id;
        _h.Settings.Configured = false;

        Assert.That((await _h.RefreshAsync(id)).Status, Is.EqualTo(ResultStatus.Unavailable));
        Assert.That((await _h.ShipmentsAsync(Client)).Value.Connected, Is.False);
        Assert.That(_h.NovaPoshta.Asked, Is.Empty);
    }

    [Test]
    public async Task The_task_checks_unfinished_recent_shipments_and_records_the_run()
    {
        await _h.AddShipmentAsync(Client, Waybill(_address));
        await _h.AddShipmentAsync(Client, Waybill(_address, "20450000000002", daysAgo: 61));
        _h.NovaPoshta.Statuses["20450123456789"] = new WaybillStatus("5", "Прямує до міста", null, null);

        var run = (await _h.SyncAsync()).Value;

        Assert.Multiple(() =>
        {
            Assert.That(run.Connected, Is.True);
            Assert.That(run.Tracked, Is.EqualTo(1), "a shipment older than 60 days is not tracked");
            Assert.That(run.Changed, Is.EqualTo(1));
        });
        var status = (await _h.StatusAsync()).Value;
        Assert.That(status.LastRunAt, Is.EqualTo(Now));
        Assert.That(status.LastChanged, Is.EqualTo(1));
        Assert.That(status.LastError, Is.Null);
    }

    [Test]
    public async Task A_failed_run_keeps_the_reason_for_the_settings_page()
    {
        await _h.AddShipmentAsync(Client, Waybill(_address));
        _h.NovaPoshta.Failure = "Нова пошта недоступна.";

        var run = await _h.SyncAsync();

        Assert.That(run.Status, Is.EqualTo(ResultStatus.Unavailable));
        Assert.That((await _h.StatusAsync()).Value.LastError, Is.EqualTo("Нова пошта недоступна."));
    }

    [Test]
    public async Task Without_a_key_the_task_does_nothing()
    {
        _h.Settings.Configured = false;

        var run = (await _h.SyncAsync()).Value;

        Assert.That(run.Connected, Is.False);
        Assert.That(_h.NovaPoshta.Asked, Is.Empty);
    }
}
