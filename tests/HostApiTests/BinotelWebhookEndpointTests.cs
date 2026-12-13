using System.Net;
using System.Text;
using Ardalis.Result;
using HostApiTests.TestSupport;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Telephony.Api.DependencyInjection;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Features.Calls.Commands.RecordBinotelCall;
using Telephony.Domain.Calls.Enums;

namespace HostApiTests;

/// <summary>TEL-001 R-03, SC-03: Binotel's «API CALL COMPLETED» with the token in the path.</summary>
public sealed class BinotelWebhookEndpointTests
{
    private const string GoodToken = "binotel-token";

    private static readonly Dictionary<string, string> CallForm = new()
    {
        ["requestType"] = "apiCallCompleted",
        ["callDetails[companyID]"] = "55",
        ["callDetails[generalCallID]"] = "3141592",
        ["callDetails[startTime]"] = "1765620000",
        ["callDetails[callType]"] = "0",
        ["callDetails[externalNumber]"] = "0504698675",
        ["callDetails[internalNumber]"] = "901",
        ["callDetails[disposition]"] = "ANSWER",
        ["callDetails[billsec]"] = "125",
        ["callDetails[employeeData][name]"] = "Олена"
    };

    [Test]
    public async Task Without_a_token_configured_the_webhook_is_not_there()
    {
        var (host, recorder) = await Start(new Settings(configured: false));
        using var _ = host;

        var response = await Post(host, GoodToken, new FormUrlEncodedContent(CallForm));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(recorder.Messages, Is.Empty);
    }

    [Test]
    public async Task A_wrong_token_or_another_company_is_refused()
    {
        var (host, recorder) = await Start(new Settings(configured: true) { Company = "77" });
        using var _ = host;

        var wrong = await Post(host, "someone-else", new FormUrlEncodedContent(CallForm));
        var company = await Post(host, GoodToken, new FormUrlEncodedContent(CallForm));

        Assert.Multiple(() =>
        {
            Assert.That(wrong.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(company.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(recorder.Messages, Is.Empty);
        });
    }

    [Test]
    public async Task A_finished_call_from_the_form_is_recorded()
    {
        var (host, recorder) = await Start(new Settings(configured: true) { Company = "55" });
        using var _ = host;

        var response = await Post(host, GoodToken, new FormUrlEncodedContent(CallForm));

        var command = (RecordBinotelCallCommand)recorder.Messages.Single();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(command.Call.BinotelCallId, Is.EqualTo(3141592L));
            Assert.That(command.Call.Direction, Is.EqualTo(CallDirection.Incoming));
            Assert.That(command.Call.EmployeeName, Is.EqualTo("Олена"));
            Assert.That(command.Call.TalkSeconds, Is.EqualTo(125));
        });
    }

    [Test]
    public async Task A_json_call_is_recorded_too()
    {
        var (host, recorder) = await Start(new Settings(configured: true));
        using var _ = host;
        const string json = """
            {"requestType":"apiCallCompleted","callDetails":{"generalCallID":7,"startTime":1765620000,"callType":1,
             "externalNumber":"0504698675","disposition":"NOANSWER"}}
            """;

        var response = await Post(host, GoodToken, new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(((RecordBinotelCallCommand)recorder.Messages.Single()).Call.Direction,
                Is.EqualTo(CallDirection.Outgoing));
        });
    }

    [Test]
    public async Task Other_request_types_get_an_empty_answer_and_record_nothing()
    {
        var (host, recorder) = await Start(new Settings(configured: true));
        using var _ = host;

        var response = await Post(host, GoodToken, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["requestType"] = "apiCallSettings", ["externalNumber"] = "0504698675"
        }));

        Assert.Multiple(async () =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(await response.Content.ReadAsStringAsync(), Is.EqualTo("{}"));
            Assert.That(recorder.Messages, Is.Empty);
        });
    }

    [Test]
    public async Task A_call_without_an_id_is_a_bad_request()
    {
        var (host, recorder) = await Start(new Settings(configured: true));
        using var _ = host;
        var form = new Dictionary<string, string>(CallForm);
        form.Remove("callDetails[generalCallID]");

        var response = await Post(host, GoodToken, new FormUrlEncodedContent(form));

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(recorder.Messages, Is.Empty);
        });
    }

    private static async Task<HttpResponseMessage> Post(IHost host, string token, HttpContent content) =>
        await host.GetTestClient().PostAsync($"/api/telephony/binotel/webhook/{token}", content);

    private static async Task<(IHost Host, RecordingSender Recorder)> Start(IBinotelSettings settings)
    {
        var (sender, recorder) = RecordingSender.Create(Result.Success(new RecordBinotelCallResponse(true)));
        var host = new HostBuilder()
            .ConfigureWebHost(web => web.UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthorization();
                    services.AddProblemDetails();
                    services.AddSingleton(settings);
                    services.AddSingleton(sender);
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseAuthorization();
                    app.UseEndpoints(endpoints => endpoints.MapTelephonyEndpoints());
                }))
            .Build();
        await host.StartAsync();
        return (host, recorder);
    }

    private sealed class Settings(bool configured) : IBinotelSettings
    {
        public string? Company { get; init; }

        public bool ApiConfigured => configured;
        public bool WebhookConfigured => configured;
        public bool WebhookTokenMatches(string? token) => configured && token == GoodToken;
        public bool CompanyAllowed(string? companyId) => Company is null || Company == companyId;
        public bool AddressAllowed(string? address) => true;
    }
}
