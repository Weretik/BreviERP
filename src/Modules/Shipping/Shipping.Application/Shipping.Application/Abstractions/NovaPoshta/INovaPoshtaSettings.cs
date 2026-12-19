namespace Shipping.Application.Abstractions.NovaPoshta;

/// <summary>Whether the Nova Poshta API key is set (SHP-001 D3); never the key itself.</summary>
public interface INovaPoshtaSettings
{
    bool Configured { get; }
}
