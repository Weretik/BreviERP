using System.Net;
using BuildingBlocks.Infrastructure.KeepinCrm;
using Microsoft.Extensions.Options;

namespace UnitTests.Platform.KeepinCrm;

/// <summary>KeepinCRM over HTTP for the readers' tests: answers every request with <paramref name="answer"/>.</summary>
internal sealed class FakeKeepinCrm(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
{
    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(answer(request));
    }

    public static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };

    /// <summary>The shared page client on this fake, without pacing unless <paramref name="perMinute"/> is set.</summary>
    public KeepinCrmPageClient Client(string? key = "secret-key", int perMinute = 0, TimeProvider? time = null) =>
        new(new HttpClient(this), Options.Create(new KeepinCrmConnectionOptions
        {
            ApiKey = key, BaseUrl = "https://keepin.test/v1", RequestsPerMinute = perMinute
        }), time ?? TimeProvider.System);
}
