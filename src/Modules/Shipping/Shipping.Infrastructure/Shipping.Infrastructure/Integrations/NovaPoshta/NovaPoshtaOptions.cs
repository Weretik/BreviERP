namespace Shipping.Infrastructure.Integrations.NovaPoshta;

/// <summary>
/// Section <c>NovaPoshta</c> (SHP-001 D3, R-06). <see cref="ApiKey"/> comes from Secret Manager (<c>nova-poshta-api-key</c>)
/// and is never logged or returned; the rest are plain environment variables.
/// </summary>
public sealed class NovaPoshtaOptions
{
    public const string Section = "NovaPoshta";

    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.novaposhta.ua/v2.0/json/";
}
