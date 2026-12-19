using Shipping.Api.DependencyInjection;
using UnitTests.TestSupport;

namespace UnitTests.Shipping.Api;

/// <summary>«Відправки» need the shipments page with its action, «Нова пошта» its own page (SHP-001 R-08, R-09).</summary>
public sealed class ShippingContractTests
{
    [TestCase("getCustomerAddresses", "GET", "access:shipments", null)]
    [TestCase("createDeliveryAddress", "POST", "access:shipments", "create")]
    [TestCase("updateDeliveryAddress", "PUT", "access:shipments", "edit")]
    [TestCase("setDefaultDeliveryAddress", "POST", "access:shipments", "edit")]
    [TestCase("deleteDeliveryAddress", "DELETE", "access:shipments", "delete")]
    [TestCase("getCustomerShipments", "GET", "access:shipments", null)]
    [TestCase("createShipment", "POST", "access:shipments", "create")]
    [TestCase("updateShipment", "PUT", "access:shipments", "edit")]
    [TestCase("deleteShipment", "DELETE", "access:shipments", "delete")]
    [TestCase("refreshShipmentStatus", "POST", "access:shipments", "view")]
    [TestCase("getShippingStatus", "GET", "access:nova-poshta-settings", null)]
    public void Operation_needs_its_page(string operation, string method, string policy, string? action)
    {
        var endpoint = MappedEndpoints.Named(app => app.MapShippingEndpoints(), operation);
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Method, Is.EqualTo(method));
            Assert.That(endpoint.Policies, Is.EqualTo(new[] { policy }));
            Assert.That(endpoint.Action, Is.EqualTo(action));
            Assert.That(endpoint.Tag, Is.EqualTo("Shipping"));
            Assert.That(endpoint.Anonymous, Is.False);
            Assert.That(ApiContract.OperationIds, Does.Contain(operation));
        });
    }
}
