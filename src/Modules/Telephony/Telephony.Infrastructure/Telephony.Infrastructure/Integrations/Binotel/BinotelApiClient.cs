using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Domain.Calls.ValueObjects;

namespace Telephony.Infrastructure.Integrations.Binotel;

/// <summary>
/// Binotel REST API 4.0 (TEL-001 R-05): <c>POST {BaseUrl}{method}.json</c> with a JSON body holding key, secret and the
/// method's parameters, paced, one wait and retry on error 106. Any failure becomes a Ukrainian reason without the key or
/// secret.
/// </summary>
internal sealed class BinotelApiClient(
    HttpClient http,
    IOptions<BinotelOptions> options,
    BinotelRequestPace pace,
    TimeProvider time) : IBinotelApi
{
    public const string NotConfigured = "Binotel не підключено: немає ключа і секрету API (Binotel__Key, Binotel__Secret).";

    /// <summary>
    /// Binotel support (19.02.2026) gives the history as two lists: incoming and outgoing calls of a period. Both are read;
    /// a failure of either fails the window, so it is read again later.
    /// </summary>
    public async Task<BinotelCallsRead> ListCallsAsync(DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken)
    {
        var incoming = await ListAsync("stats/incoming-calls-for-period", "0", from, to, cancellationToken);
        if (!incoming.IsAvailable) return incoming;
        var outgoing = await ListAsync("stats/outgoing-calls-for-period", "1", from, to, cancellationToken);
        if (!outgoing.IsAvailable) return outgoing;
        return new BinotelCallsRead([.. incoming.Calls, .. outgoing.Calls], [.. incoming.Skipped, .. outgoing.Skipped],
            null);
    }

    private async Task<BinotelCallsRead> ListAsync(string method, string callType, DateTimeOffset from,
        DateTimeOffset to, CancellationToken cancellationToken)
    {
        var answer = await PostAsync(method, new JsonObject
        {
            ["startTime"] = from.ToUnixTimeSeconds(),
            ["stopTime"] = to.ToUnixTimeSeconds()
        }, cancellationToken);
        if (answer.Failure is not null) return BinotelCallsRead.Unavailable(answer.Failure);
        try
        {
            return BinotelCallsParser.Parse(answer.Body, callType);
        }
        catch (FormatException)
        {
            return BinotelCallsRead.Unavailable("Binotel: незрозуміла відповідь зі списком дзвінків.");
        }
    }

    public async Task<BinotelRecordingRead> GetRecordingAsync(BinotelCallId id, CancellationToken cancellationToken)
    {
        var answer = await PostAsync("stats/call-record", new JsonObject { ["generalCallID"] = id.ToString() },
            cancellationToken);
        if (answer.Failure is not null) return BinotelRecordingRead.Unavailable(answer.Failure);
        var url = answer.Body?["url"]?.GetValueKind() == JsonValueKind.String ? answer.Body["url"]!.GetValue<string>() : null;
        return new BinotelRecordingRead(Uri.TryCreate(url, UriKind.Absolute, out var link)
                                        && link.Scheme == Uri.UriSchemeHttps ? url : null, null);
    }

    private async Task<(JsonNode? Body, string? Failure)> PostAsync(string method, JsonObject parameters,
        CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.Key) || string.IsNullOrWhiteSpace(settings.Secret))
            return (null, NotConfigured);

        parameters["key"] = settings.Key.Trim();
        parameters["secret"] = settings.Secret.Trim();
        var baseUrl = settings.BaseUrl.EndsWith('/') ? settings.BaseUrl : settings.BaseUrl + "/";
        var url = new Uri(baseUrl + method + ".json");
        for (var attempt = 1; ; attempt++)
        {
            await pace.WaitAsync(settings.RequestsPerMinute, cancellationToken);
            var (body, code, failure) = await SendAsync(url, parameters, cancellationToken);
            if (failure is not null) return (null, failure);
            if (code == "106" && attempt == 1)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.TooFrequentWaitSeconds), time, cancellationToken);
                continue;
            }

            return code is null ? (body, null) : (null, ErrorText(code, body));
        }
    }

    private async Task<(JsonNode? Body, string? Code, string? Failure)> SendAsync(Uri url, JsonObject parameters,
        CancellationToken cancellationToken)
    {
        HttpResponseMessage response;
        try
        {
            response = await http.PostAsJsonAsync(url, parameters, cancellationToken);
        }
        catch (HttpRequestException)
        {
            return (null, null, "Binotel недоступний.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, null, "Binotel не відповів вчасно.");
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
                return (null, null, $"Binotel недоступний: HTTP {(int)response.StatusCode}.");
            JsonNode? body;
            try
            {
                body = JsonNode.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            }
            catch (JsonException)
            {
                return (null, null, "Binotel: некоректна відповідь JSON.");
            }

            var status = Text(body?["status"]);
            return string.Equals(status, "success", StringComparison.OrdinalIgnoreCase)
                ? (body, null, null)
                : (body, Text(body?["code"]) ?? "?", null);
        }
    }

    private static string ErrorText(string code, JsonNode? body) => code switch
    {
        "120" => "Binotel: компанію вимкнено. Зверніться до Binotel.",
        "121" => "Binotel: невірний ключ або секрет API. Перевірте binotel-key і binotel-secret.",
        "106" => "Binotel: забагато запитів. Наступний запуск продовжить.",
        _ => $"Binotel повернув помилку {code}: {Text(body?["message"]) ?? "без опису"}."
    };

    private static string? Text(JsonNode? node) => node switch
    {
        JsonValue value when value.GetValueKind() == JsonValueKind.String => value.GetValue<string>(),
        JsonValue value => value.ToJsonString().ToString(CultureInfo.InvariantCulture),
        _ => null
    };
}
