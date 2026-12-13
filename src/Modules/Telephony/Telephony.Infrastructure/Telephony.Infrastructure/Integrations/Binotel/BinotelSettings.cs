using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Telephony.Application.Abstractions.Binotel;

namespace Telephony.Infrastructure.Integrations.Binotel;

/// <summary>What of <see cref="BinotelOptions"/> is set; compares the webhook token in constant time (D8).</summary>
internal sealed class BinotelSettings(IOptions<BinotelOptions> options) : IBinotelSettings
{
    private BinotelOptions Value => options.Value;

    public bool ApiConfigured => !string.IsNullOrWhiteSpace(Value.Key) && !string.IsNullOrWhiteSpace(Value.Secret);

    public bool WebhookConfigured => !string.IsNullOrWhiteSpace(Value.WebhookToken);

    public bool WebhookTokenMatches(string? token)
    {
        var expected = Value.WebhookToken?.Trim();
        if (string.IsNullOrEmpty(expected) || string.IsNullOrEmpty(token)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(expected));
    }

    public bool CompanyAllowed(string? companyId) =>
        string.IsNullOrWhiteSpace(Value.CompanyId) || string.Equals(Value.CompanyId.Trim(), companyId?.Trim(), StringComparison.Ordinal);

    public bool AddressAllowed(string? address)
    {
        var list = (Value.AllowedIps ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return list.Length == 0 || (address is not null && list.Contains(address, StringComparer.OrdinalIgnoreCase));
    }
}
