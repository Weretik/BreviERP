using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crm.Application.Abstractions.Leads;

namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// GET of one KeepinCRM page with header X-Auth-Token, for the leads source (the client sync in Counterparties has its
/// own). Any network, HTTP or JSON failure is <see cref="KeepinCrmLeadsUnavailableException"/> with a Ukrainian reason; Brevi data stays unchanged.
/// </summary>
internal static class KeepinCrmPageReader
{
    /// <summary>The API key, or the refusal when KeepinCRM is not set up.</summary>
    public static string ApiKey(KeepinCrmLeadOptions settings) =>
        string.IsNullOrWhiteSpace(settings.ApiKey)
            ? throw new KeepinCrmLeadsUnavailableException("KeepinCRM не налаштовано: немає ключа API (KeepinCrm__ApiKey).")
            : settings.ApiKey;

    public static string BaseUrl(KeepinCrmLeadOptions settings) =>
        settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/";

    public static async Task<JsonNode?> GetAsync(HttpClient http, Uri url, string apiKey, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("X-Auth-Token", apiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException error)
        {
            throw new KeepinCrmLeadsUnavailableException("KeepinCRM недоступний. Дані в Brevi не змінено.", error);
        }
        catch (TaskCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            throw new KeepinCrmLeadsUnavailableException("KeepinCRM не відповів вчасно. Дані в Brevi не змінено.", error);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new KeepinCrmLeadsUnavailableException(
                    $"KeepinCRM повернув HTTP {(int)response.StatusCode}. Дані в Brevi не змінено.");

            try
            {
                return JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            }
            catch (JsonException error)
            {
                throw new KeepinCrmLeadsUnavailableException("KeepinCRM повернув некоректну відповідь JSON.", error);
            }
        }
    }
}
