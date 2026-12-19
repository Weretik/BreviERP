using Shipping.Application.Features.Addresses.Commands.CreateDeliveryAddress;
using Shipping.Application.Features.Shipments.Commands.CreateShipment;
using Shipping.Application.Features.Shipments.Queries.GetCustomerShipments;
using static UnitTests.Shipping.Application.ShippingTestHarness;

namespace UnitTests.Shipping.Application;

/// <summary>Ukrainian messages of the «Відправки» forms (SHP-001 R-01, R-03).</summary>
public sealed class ShippingValidatorsTests
{
    [Test]
    public void An_empty_address_form_names_each_field()
    {
        var result = new CreateDeliveryAddressValidator()
            .Validate(new CreateDeliveryAddressCommand(Client, new(null, " ", null, null, null, null, null)));

        Assert.That(result.Errors.Select(x => x.ErrorMessage), Is.SupersetOf(new[]
        {
            "Оберіть: відділення, поштомат або кур'єр.", "Вкажіть місто.", "Вкажіть номер відділення або адресу.",
            "Вкажіть отримувача.", "Вкажіть телефон отримувача."
        }));
    }

    [Test]
    public void A_shipment_without_waybill_address_or_seats_is_refused()
    {
        var result = new CreateShipmentValidator()
            .Validate(new CreateShipmentCommand(Client, new(null, default, 0, null, Guid.Empty)));

        Assert.That(result.Errors.Select(x => x.ErrorMessage), Is.SupersetOf(new[]
        {
            "Вкажіть номер ТТН.", "Вкажіть дату відправки.", "Кількість місць — від 1 до 99.", "Оберіть адресу доставки."
        }));
    }

    [Test]
    public void An_unknown_filter_is_refused()
    {
        var result = new GetCustomerShipmentsValidator()
            .Validate(new GetCustomerShipmentsQuery(Client, (ShipmentFilter)(-1)));

        Assert.That(result.Errors.Select(x => x.ErrorMessage), Does.Contain("Невідомий фільтр відправок."));
    }

    [Test]
    public void A_valid_address_passes() =>
        Assert.That(new CreateDeliveryAddressValidator().Validate(new CreateDeliveryAddressCommand(Client, Branch())).IsValid,
            Is.True);
}
