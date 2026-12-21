using BuildingBlocks.Domain.Identifiers.People;
using Shipping.Application.Abstractions.Customers;
using static UnitTests.Shipping.Application.ShippingTestHarness;

namespace UnitTests.Shipping.Application.Shipments;

/// <summary>Which of the client's legal entities received a shipment, and the shipments of merged cards (CP-004 R-05, R-06).</summary>
public sealed class ShipmentLegalEntityTests
{
    private static readonly CustomerLegalEntityId Entity = new(Guid.Parse("0193e000-0000-7000-8000-0000000000e1"));
    private ShippingTestHarness _h = null!;
    private Guid _address;

    [SetUp]
    public async Task SetUp()
    {
        _h = new ShippingTestHarness();
        _h.Customers.LegalEntities.Add((new CustomerId(10), new ShippingLegalEntity(Entity, "ТОВ «Папір-Мал»", "12345678")));
        _address = (await _h.AddAddressAsync(Client, Branch())).Value.Id;
    }

    [TearDown]
    public void TearDown() => _h.Dispose();

    [Test]
    public async Task A_shipment_keeps_the_entity_as_it_was_when_chosen()
    {
        var input = Waybill(_address) with { LegalEntityId = Entity.Value };
        var id = (await _h.AddShipmentAsync(Client, input)).Value.Id;
        _h.Customers.LegalEntities.Clear();

        var changed = await _h.ChangeShipmentAsync(id, input with { Seats = 2 });
        var listed = (await _h.ShipmentsAsync(Client)).Value.Items.Single();

        Assert.That(changed.IsSuccess, Is.True, "a removed entity stays on the shipment");
        Assert.That((listed.LegalEntityId, listed.LegalEntityName, listed.LegalEntityTaxCode),
            Is.EqualTo(((Guid?)Entity.Value, "ТОВ «Папір-Мал»", "12345678")));
    }

    [Test]
    public async Task An_entity_of_another_client_is_refused()
    {
        var other = (await _h.AddAddressAsync(OtherClient, Branch())).Value.Id;

        var result = await _h.AddShipmentAsync(OtherClient, Waybill(other) with { LegalEntityId = Entity.Value });

        Assert.That(result.IsSuccess, Is.False);
        Assert.That((await _h.ShipmentsAsync(OtherClient)).Value.Total, Is.Zero);
    }

    [Test]
    public async Task The_card_shows_the_shipments_of_a_merged_client_once()
    {
        await _h.AddShipmentAsync(Client, Waybill(_address));
        var other = (await _h.AddAddressAsync(OtherClient, Branch())).Value.Id;
        await _h.AddShipmentAsync(OtherClient, Waybill(other, "20450000000002"));
        _h.Customers.MergedInto[Client] = [new CustomerId(11)];

        var page = (await _h.ShipmentsAsync(Client)).Value;

        Assert.That(page.Total, Is.EqualTo(2));
        Assert.That(page.Items.Select(x => x.WaybillNumber),
            Is.EquivalentTo(new[] { "20450123456789", "20450000000002" }));
    }
}
