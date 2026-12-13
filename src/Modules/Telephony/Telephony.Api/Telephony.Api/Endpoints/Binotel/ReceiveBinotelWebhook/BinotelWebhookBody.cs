using System.Text.Json;
using System.Text.Json.Nodes;
using Telephony.Application.Features.Calls.Shared.Binotel;

namespace Telephony.Api.Endpoints.Binotel.ReceiveBinotelWebhook;

/// <summary>
/// The webhook body as <see cref="BinotelFields"/>: a form (<c>callDetails[generalCallID]=…</c>, as Binotel posts) or
/// JSON (TEL-001 R-03). Null when the body is neither.
/// </summary>
internal static class BinotelWebhookBody
{
    public const int MaxBytes = 256 * 1024;

    public static async Task<BinotelFields?> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (request.ContentLength > MaxBytes) return null;
        if (request.HasFormContentType)
        {
            var form = await request.ReadFormAsync(cancellationToken);
            return BinotelFields.FromForm(form.Select(x => new KeyValuePair<string, string?>(x.Key, x.Value.ToString())));
        }

        try
        {
            var node = await JsonNode.ParseAsync(request.Body, cancellationToken: cancellationToken);
            return node is JsonObject ? BinotelFields.FromJson(node) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
