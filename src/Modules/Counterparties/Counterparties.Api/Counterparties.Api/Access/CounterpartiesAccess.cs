namespace Counterparties.Api.Access;

/// <summary>«Права доступу» policies of the Counterparties endpoints (ACC-001).</summary>
internal static class CounterpartiesAccess
{
    /// <summary>«Менеджер сервісу › Контрагенти»: clients with their contacts, and suppliers.</summary>
    public const string Counterparties = "access:counterparties";

    /// <summary>
    /// Legal entities of a client, to read: the card itself and the forms of a deal, a shipment and a payment, where the
    /// person chooses which of them it was (CP-004 R-08).
    /// </summary>
    public const string CustomerNames = "access:counterparties|deals|shipments|accounting";
}
