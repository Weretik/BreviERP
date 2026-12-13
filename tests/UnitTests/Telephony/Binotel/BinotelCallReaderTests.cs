using System.Text.Json.Nodes;
using Telephony.Application.Features.Calls.Shared.Binotel;
using Telephony.Domain.Calls.Enums;

namespace UnitTests.Telephony.Binotel;

/// <summary>A Binotel call read from JSON or from the form Binotel posts (TEL-001 R-01, R-03).</summary>
public sealed class BinotelCallReaderTests
{
    private const string Json = """
        {"requestType":"apiCallCompleted","callDetails":{"companyID":"55","generalCallID":"3141592",
         "startTime":1765620000,"callType":"0","internalNumber":"901","externalNumber":"0504698675",
         "waitsec":7,"billsec":"125","disposition":"ANSWER","employeeData":{"name":"Олена","email":"x@y"}}}
        """;

    [Test]
    public void A_json_call_is_read_with_text_numbers()
    {
        var read = BinotelCallReader.Read(BinotelFields.FromJson(JsonNode.Parse(Json)).Under("callDetails"));

        var facts = read.Facts!.Value;
        Assert.Multiple(() =>
        {
            Assert.That(read.CompanyId, Is.EqualTo("55"));
            Assert.That(facts.BinotelCallId, Is.EqualTo(3141592L));
            Assert.That(facts.StartedAt, Is.EqualTo(DateTimeOffset.FromUnixTimeSeconds(1765620000)));
            Assert.That(facts.Direction, Is.EqualTo(CallDirection.Incoming));
            Assert.That(facts.EmployeeName, Is.EqualTo("Олена"));
            Assert.That(facts.WaitSeconds, Is.EqualTo(7));
            Assert.That(facts.TalkSeconds, Is.EqualTo(125));
        });
    }

    [Test]
    public void A_form_call_reads_the_same()
    {
        var form = new Dictionary<string, string?>
        {
            ["requestType"] = "apiCallCompleted",
            ["callDetails[generalCallID]"] = "3141592",
            ["callDetails[startTime]"] = "1765620000",
            ["callDetails[callType]"] = "1",
            ["callDetails[externalNumber]"] = "0504698675",
            ["callDetails[employeeData][name]"] = "Олена",
            ["callDetails[billsec]"] = "12.0"
        };

        var facts = BinotelCallReader.Read(BinotelFields.FromForm(form).Under("callDetails")).Facts!.Value;

        Assert.Multiple(() =>
        {
            Assert.That(facts.Direction, Is.EqualTo(CallDirection.Outgoing));
            Assert.That(facts.EmployeeName, Is.EqualTo("Олена"));
            Assert.That(facts.TalkSeconds, Is.EqualTo(12));
            Assert.That(facts.WaitSeconds, Is.Zero);
        });
    }

    [TestCase("""{"startTime":1,"callType":0}""", "generalCallID")]
    [TestCase("""{"generalCallID":5,"callType":0}""", "час початку")]
    [TestCase("""{"generalCallID":5,"startTime":1,"callType":3}""", "тип дзвінка")]
    public void A_call_without_required_fields_has_a_reason(string json, string reason) =>
        Assert.That(BinotelCallReader.Read(BinotelFields.FromJson(JsonNode.Parse(json))).Error, Does.Contain(reason));
}
