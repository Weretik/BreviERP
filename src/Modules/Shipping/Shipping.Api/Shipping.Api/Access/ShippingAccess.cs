namespace Shipping.Api.Access;

/// <summary>
/// «Права доступу» of «Відправки» (SHP-001 R-08): page <c>shipments</c> (the client card tab: addresses and waybills; Admin
/// and Manager by default) and page <c>nova-poshta-settings</c> «Нова пошта» (whether the key is set and the last run of
/// the status task; Admin by default). The director always passes.
/// </summary>
internal static class ShippingAccess
{
    public const string Shipments = "access:shipments";
    public const string Settings = "access:nova-poshta-settings";
}
