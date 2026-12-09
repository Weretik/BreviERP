using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Microsoft.Extensions.Options;

namespace Crm.Infrastructure.Integrations.KeepinCrm.Tasks;

/// <summary>
/// GET {BaseUrl}tasks?page=N with header X-Auth-Token, until pagination.total_pages (TSK-002 R-01). Paced below
/// KeepinCRM's 100 requests a minute; a 429 waits once as KeepinCRM asks. Any failure is an «unavailable» result and
/// nothing is written. The key is never logged or put in a message.
/// </summary>
internal sealed class KeepinCrmTaskHttpSource(
    HttpClient http,
    IOptions<KeepinCrmTaskOptions> options,
    TimeProvider time) : IKeepinCrmTaskSource
{
    private const string Unchanged = "Дані в Brevi не змінено.";
    private static readonly TimeSpan MaxRetryWait = TimeSpan.FromMinutes(1);

    private DateTimeOffset? _lastRequest;

    public async Task<KeepinCrmTasksResult> GetAllAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            return KeepinCrmTasksResult.Unavailable(
                $"KeepinCRM не налаштовано: немає ключа API (KeepinCrm__ApiKey). {Unchanged}");

        var baseUrl = settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/";
        var all = new List<KeepinCrmTask>();
        for (var page = 1; page <= settings.TaskMaxPages; page++)
        {
            var (payload, failure) = await GetPageAsync(new Uri($"{baseUrl}tasks?page={page}"), settings,
                cancellationToken);
            if (failure is not null) return KeepinCrmTasksResult.Unavailable(failure);

            var parsed = KeepinCrmTaskParser.ParsePage(payload);
            all.AddRange(parsed.Tasks);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return KeepinCrmTasksResult.Success(all);
        }

        return KeepinCrmTasksResult.Unavailable(
            $"KeepinCRM має більше ніж {settings.TaskMaxPages} сторінок завдань. {Unchanged}");
    }

    private async Task<(JsonNode? Payload, string? Failure)> GetPageAsync(Uri url, KeepinCrmTaskOptions settings,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            await PaceAsync(settings.TaskRequestsPerMinute, cancellationToken);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("X-Auth-Token", settings.ApiKey!);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            HttpResponseMessage response;
            try
            {
                response = await http.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException)
            {
                return (null, $"KeepinCRM недоступний. {Unchanged}");
            }
            catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return (null, $"KeepinCRM не відповів вчасно. {Unchanged}");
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
                    return (null, $"KeepinCRM недоступний: HTTP {(int)response.StatusCode}. {Unchanged}");

                try
                {
                    return (JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken)), null);
                }
                catch (JsonException)
                {
                    return (null, $"KeepinCRM недоступний: некоректна відповідь JSON. {Unchanged}");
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
