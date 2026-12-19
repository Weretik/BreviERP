using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Domain.Shipments.Tracking;

namespace Shipping.Infrastructure.Integrations.NovaPoshta;

/// <summary>
/// Nova Poshta API 2.0 (SHP-001 R-06): <c>POST {BaseUrl}</c> with <c>TrackingDocument.getStatusDocuments</c> for up to 100
/// waybills. Read only: nothing is created or changed at Nova Poshta. Any failure becomes a Ukrainian reason without the
/// key.
/// </summary>
internal sealed class NovaPoshtaApiClient(HttpClient http, IOptions<NovaPoshtaOptions> options) : INovaPoshtaApi
{
    public const string NotConfigured = "Нову пошту не підключено: немає API-ключа (NovaPoshta__ApiKey).";

    public async Task<WaybillStatusesRead> GetStatusesAsync(IReadOnlyList<WaybillQuery> waybills,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey)) return WaybillStatusesRead.Unavailable(NotConfigured);
        if (waybills.Count == 0) return new WaybillStatusesRead(new Dictionary<string, WaybillStatus>(), null);
        if (waybills.Count > INovaPoshtaApi.MaxWaybills)
            throw new ArgumentOutOfRangeException(nameof(waybills), "Nova Poshta takes at most 100 waybills a request.");

        var documents = new JsonArray();
        foreach (var waybill in waybills)
        {
            var document = new JsonObject { ["DocumentNumber"] = waybill.Number };
            if (!string.IsNullOrWhiteSpace(waybill.Phone)) document["Phone"] = waybill.Phone;
            documents.Add(document);
        }

        var request = new JsonObject
        {
            ["apiKey"] = settings.ApiKey.Trim(),
            ["modelName"] = "TrackingDocument",
            ["calledMethod"] = "getStatusDocuments",
            ["methodProperties"] = new JsonObject { ["Documents"] = documents }
        };
        var (body, failure) = await SendAsync(new Uri(settings.BaseUrl), request, cancellationToken);
        if (failure is not null) return WaybillStatusesRead.Unavailable(failure);
        if (body?["success"]?.GetValueKind() != JsonValueKind.True)
            return WaybillStatusesRead.Unavailable(
                $"Нова пошта повернула помилку: {NovaPoshtaStatusParser.Errors(body) ?? "без опису"}.");
        return new WaybillStatusesRead(NovaPoshtaStatusParser.Parse(body), null);
    }

    private async Task<(JsonNode? Body, string? Failure)> SendAsync(Uri url, JsonObject request,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(url, request, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, "Нова пошта недоступна.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, "Нова пошта не відповіла вчасно.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode) return (null, $"Нова пошта недоступна: HTTP {(int)response.StatusCode}.");
            try
            {
                return (JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken)), null);
            }
            catch (JsonException)
            {
                return (null, "Нова пошта: некоректна відповідь JSON.");
            }
        }
    }
}
