using System.Text.Json;
using Crm.Api.DependencyInjection;
using UnitTests.TestSupport;

namespace UnitTests.Crm.MyDay;

/// <summary>«Мій день» operations and policies match the generated contract docs/sdd/contracts/openapi.json (LEAD-001 R-17).</summary>
public sealed class MyDayContractTests
{
    [TestCase("MyDay", "getCrmMyDay", "access:my-day", null, null)]
    [TestCase("MyDay", "createCrmMyDayTask", "access:my-day", null, "edit")]
    public void Operation_exists_with_its_policy(string tag, string operation, string groupPolicy,
        string? endpointPolicy, string? action)
    {
        var endpoint = MappedEndpoints.Named(app => app.MapCrmEndpoints(), operation);
        Assert.Multiple(() =>
        {
            Assert.That(endpoint.Tag, Is.EqualTo(tag));
            Assert.That(endpoint.Policies, Is.EqualTo(new[] { groupPolicy, endpointPolicy }.OfType<string>()));
            Assert.That(endpoint.Action, Is.EqualTo(action));
            Assert.That(ApiContract.OperationIds, Does.Contain(operation));
        });
    }
}
