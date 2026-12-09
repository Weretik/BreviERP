using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Infrastructure.KeepinCrm;

/// <summary>
/// The one HTTP reader of KeepinCRM for every module: GET {BaseUrl}{path} with header X-Auth-Token, paced at
/// <see cref="KeepinCrmConnectionOptions.RequestsPerMinute"/> within one run, one wait and retry on 429 as KeepinCRM asks.
/// Any failure (no key, network, timeout, HTTP status, bad JSON) is an «unavailable» page with a Ukrainian reason; the
/// key is never logged or put in a message. Each module keeps only its paging loop and parser. A typed HttpClient, new
/// for every reader, so the pace belongs to one run.
/// </summary>
public sealed class KeepinCrmPageClient(HttpClient http, IOptions<KeepinCrmConnectionOptions> options, TimeProvider time)
{
    public const string Unchanged = "Дані в Brevi не змінено.";
    private static readonly TimeSpan MaxRetryWait = TimeSpan.FromMinutes(1);

    private DateTimeOffset? _lastRequest;

    /// <summary>Reads one page; <paramref name="pathAndQuery"/> is relative to the base URL, such as "tasks?page=2".</summary>
    public async Task<KeepinCrmPage> GetAsync(string pathAndQuery, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            return KeepinCrmPage.Unavailable($"KeepinCRM не налаштовано: немає ключа API (KeepinCrm__ApiKey). {Unchanged}");

        var baseUrl = settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/";
        var url = new Uri(baseUrl + pathAndQuery);
        for (var attempt = 1; ; attempt++)
        {
            await PaceAsync(settings.RequestsPerMinute, cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("X-Auth-Token", settings.ApiKey);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage response;
            try
            {
                response = await http.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException)
            {
                return KeepinCrmPage.Unavailable($"KeepinCRM недоступний. {Unchanged}");
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return KeepinCrmPage.Unavailable($"KeepinCRM не відповів вчасно. {Unchanged}");
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt == 1)
                {
                    var wait = response.Headers.RetryAfter?.Delta ?? MaxRetryWait;
                    await Task.Delay(wait < MaxRetryWait ? wait : MaxRetryWait, time, cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                    return KeepinCrmPage.Unavailable(
                        $"KeepinCRM недоступний: HTTP {(int)response.StatusCode}. {Unchanged}");

                try
                {
                    return KeepinCrmPage.Read(JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken)));
                }
                catch (JsonException)
                {
                    return KeepinCrmPage.Unavailable($"KeepinCRM недоступний: некоректна відповідь JSON. {Unchanged}");
                }
            }
        }
    }

    private async Task PaceAsync(int requestsPerMinute, CancellationToken cancellationToken)
    {
        if (requestsPerMinute > 0 && _lastRequest is { } last)
        {
            var wait = last + TimeSpan.FromMinutes(1) / requestsPerMinute - time.GetUtcNow();
            if (wait > TimeSpan.Zero) await Task.Delay(wait, time, cancellationToken);
        }

        _lastRequest = time.GetUtcNow();
    }
}
