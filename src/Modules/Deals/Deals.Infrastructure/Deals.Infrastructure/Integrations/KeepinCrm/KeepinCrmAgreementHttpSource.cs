using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Microsoft.Extensions.Options;

namespace Deals.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// GET {BaseUrl}agreements?page=N with header X-Auth-Token, until pagination.total_pages: every agreement, archived ones
/// too. Paced below KeepinCRM's 100 requests a minute; a 429 waits once as KeepinCRM asks. Any failure is an
/// «unavailable» result and nothing is written. The key is never logged or put in a message.
/// </summary>
internal sealed class KeepinCrmAgreementHttpSource(
    HttpClient http,
    IOptions<KeepinCrmDealOptions> options,
    TimeProvider time) : IKeepinCrmAgreementSource
{
    private const string Unchanged = "Дані в Brevi не змінено.";
    private static readonly TimeSpan MaxRetryWait = TimeSpan.FromMinutes(1);

    private DateTimeOffset? _lastRequest;

    public async Task<KeepinCrmAgreementsResult> GetAllAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
            return KeepinCrmAgreementsResult.Unavailable(
                $"KeepinCRM не налаштовано: немає ключа API (KeepinCrm__ApiKey). {Unchanged}");

        var baseUrl = settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/";
        var all = new List<KeepinCrmAgreement>();
        for (var page = 1; page <= settings.AgreementMaxPages; page++)
        {
            var (payload, failure) = await GetPageAsync(new Uri($"{baseUrl}agreements?page={page}"), settings,
                cancellationToken);
            if (failure is not null) return KeepinCrmAgreementsResult.Unavailable(failure);

            var parsed = KeepinCrmAgreementParser.ParsePage(payload);
            all.AddRange(parsed.Agreements);
            if (parsed.Rows == 0 || page >= (parsed.TotalPages ?? page))
                return KeepinCrmAgreementsResult.Success(all);
        }

        return KeepinCrmAgreementsResult.Unavailable(
            $"KeepinCRM має більше ніж {settings.AgreementMaxPages} сторінок угод. {Unchanged}");
    }

    private async Task<(JsonNode? Payload, string? Failure)> GetPageAsync(Uri url, KeepinCrmDealOptions settings,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            await PaceAsync(settings.AgreementRequestsPerMinute, cancellationToken);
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
