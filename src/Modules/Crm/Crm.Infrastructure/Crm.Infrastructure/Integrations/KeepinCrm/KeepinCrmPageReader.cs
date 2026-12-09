using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Crm.Application.Abstractions.Customers.KeepinCrm;

namespace Crm.Infrastructure.Integrations.KeepinCrm;

/// <summary>
/// GET of one KeepinCRM page with header X-Auth-Token, for the clients and the leads sources. Any network, HTTP or JSON
/// failure is <see cref="KeepinCrmClientsUnavailableException"/> with a Ukrainian reason; Brevi data stays unchanged.
/// </summary>
internal static class KeepinCrmPageReader
{
    /// <summary>The API key, or the refusal when KeepinCRM is not set up.</summary>
    public static string ApiKey(KeepinCrmClientOptions settings) =>
        string.IsNullOrWhiteSpace(settings.ApiKey)
            ? throw new KeepinCrmClientsUnavailableException("KeepinCRM не налаштовано: немає ключа API (KeepinCrm__ApiKey).")
            : settings.ApiKey;

    public static string BaseUrl(KeepinCrmClientOptions settings) =>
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
            throw new KeepinCrmClientsUnavailableException("KeepinCRM недоступний. Дані в Brevi не змінено.", error);
        }
        catch (TaskCanceledException error) when (!cancellationToken.IsCancellationRequested)
        {
            throw new KeepinCrmClientsUnavailableException("KeepinCRM не відповів вчасно. Дані в Brevi не змінено.", error);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                throw new KeepinCrmClientsUnavailableException(
                    $"KeepinCRM повернув HTTP {(int)response.StatusCode}. Дані в Brevi не змінено.");

            try
            {
                return JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            }
            catch (JsonException error)
            {
                throw new KeepinCrmClientsUnavailableException("KeepinCRM повернув некоректну відповідь JSON.", error);
            }
        }
    }
}
