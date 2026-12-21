using Ardalis.Result;
using Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;
using Shipping.Domain.Shipments.Tracking;
using static UnitTests.Shipping.Application.ShippingTestHarness;

namespace UnitTests.Shipping.Application.Shipments;

/// <summary>«Відправки»: a waybill of a client with a copy of the address (SHP-001 R-03..R-05).</summary>
public sealed class ShipmentCommandsTests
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
    public async Task A_waybill_is_saved_with_a_copy_of_the_address()
    {
        var created = await _h.AddShipmentAsync(Client, Waybill(_address, "20 4501 2345 6789"));

        Assert.That(created.Status, Is.EqualTo(ResultStatus.Created));
        await _h.ChangeAddressAsync(_address, Branch("Одеса", "1"));
        var page = (await _h.ShipmentsAsync(Client)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(page.Total, Is.EqualTo(1));
            Assert.That(page.Connected, Is.True);
            Assert.That(page.Items[0].WaybillNumber, Is.EqualTo("20450123456789"));
            Assert.That(page.Items[0].Address.City, Is.EqualTo("Київ"), "a later change of the address changes no shipment");
            Assert.That(page.Items[0].State, Is.EqualTo("notChecked"));
        });
    }

    [Test]
    public async Task A_waybill_is_in_the_crm_once()
    {
        await _h.AddShipmentAsync(Client, Waybill(_address));
        var other = (await _h.AddAddressAsync(OtherClient, Branch())).Value.Id;

        var again = await _h.AddShipmentAsync(OtherClient, Waybill(other));

        Assert.That(again.Status, Is.EqualTo(ResultStatus.Conflict));
    }

    [Test]
    public async Task A_repeated_request_returns_the_first_shipment()
    {
        var request = Guid.NewGuid();
        var first = await _h.AddShipmentAsync(Client, Waybill(_address), request);
        var again = await _h.AddShipmentAsync(Client, Waybill(_address), request);

        Assert.That(again.Value.Id, Is.EqualTo(first.Value.Id));
        Assert.That((await _h.ShipmentsAsync(Client)).Value.Total, Is.EqualTo(1));
    }

    [Test]
    public async Task An_address_of_another_client_is_refused()
    {
        var other = (await _h.AddAddressAsync(OtherClient, Branch())).Value.Id;

        var result = await _h.AddShipmentAsync(Client, Waybill(other));

        Assert.That(result.IsSuccess, Is.False);
    }

    [Test]
    public async Task A_shipment_is_changed_and_removed()
    {
        var id = (await _h.AddShipmentAsync(Client, Waybill(_address))).Value.Id;

        var changed = await _h.ChangeShipmentAsync(id, Waybill(_address, "20450000000001", daysAgo: 1) with { Seats = 3 });
        Assert.That(changed.Value.Seats, Is.EqualTo(3));
        Assert.That(changed.Value.WaybillNumber, Is.EqualTo("20450000000001"));

        Assert.That((await _h.DeleteShipmentAsync(id)).IsSuccess, Is.True);
        Assert.That((await _h.ShipmentsAsync(Client)).Value.Total, Is.Zero);
        Assert.That((await _h.DeleteShipmentAsync(id)).IsSuccess, Is.True, "a repeated removal succeeds");
    }

    [Test]
    public async Task A_received_shipment_cannot_be_changed_and_filters_split_the_list()
    {
        var id = (await _h.AddShipmentAsync(Client, Waybill(_address))).Value.Id;
        await _h.AddShipmentAsync(Client, Waybill(_address, "20450000000002"));
        _h.NovaPoshta.Statuses["20450123456789"] = new WaybillStatus("9", "Відправлення отримано", null, Now);
        await _h.RefreshAsync(id);

        var change = await _h.ChangeShipmentAsync(id, Waybill(_address));

        Assert.That(change.Status, Is.EqualTo(ResultStatus.Conflict));
        Assert.That((await _h.ShipmentsAsync(Client, ShipmentFilter.Received)).Value.Total, Is.EqualTo(1));
        Assert.That((await _h.ShipmentsAsync(Client, ShipmentFilter.Active)).Value.Total, Is.EqualTo(1));
    }
}
