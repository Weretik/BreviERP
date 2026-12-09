namespace Counterparties.Api.Access;

/// <summary>«Права доступу» policies of the Counterparties endpoints (ACC-001).</summary>
internal static class CounterpartiesAccess
{
    /// <summary>«Менеджер сервісу › Контрагенти»: clients with their contacts, and suppliers.</summary>
    public const string Counterparties = "access:counterparties";
}
