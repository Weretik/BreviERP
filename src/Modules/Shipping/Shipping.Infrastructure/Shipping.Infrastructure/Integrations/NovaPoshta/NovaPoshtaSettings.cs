using Microsoft.Extensions.Options;
using Shipping.Application.Abstractions.NovaPoshta;

namespace Shipping.Infrastructure.Integrations.NovaPoshta;

/// <summary>Whether <see cref="NovaPoshtaOptions.ApiKey"/> is set (D3).</summary>
internal sealed class NovaPoshtaSettings(IOptions<NovaPoshtaOptions> options) : INovaPoshtaSettings
{
    public bool Configured => !string.IsNullOrWhiteSpace(options.Value.ApiKey);
}
