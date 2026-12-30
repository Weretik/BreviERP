using System.Net;
using System.Text;
using Correspondence.Infrastructure.Integrations.Gmail;
using Microsoft.Extensions.Options;

namespace UnitTests.Correspondence.Gmail;

/// <summary>Google's answers in order, and what was asked.</summary>
internal sealed class FakeGoogleHandler : HttpMessageHandler
{
    public static IOptions<GmailReadingOptions> Settings { get; } = Options.Create(new GmailReadingOptions
    {
        ClientId = "client-1", ClientSecret = "secret-1", LettersPerMinute = 0, RetryWaitSeconds = 0
    });

    private readonly Queue<(HttpStatusCode Status, string Body)> _answers = new();
    public List<(Uri Url, string? Token, string Body)> Requests { get; } = [];

    public void Answer(string json, HttpStatusCode status = HttpStatusCode.OK) => _answers.Enqueue((status, json));

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add((request.RequestUri!, request.Headers.Authorization?.Parameter,
            request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)));
        var (status, body) = _answers.Dequeue();
        return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    }
}
