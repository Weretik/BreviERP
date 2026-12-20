namespace Accounting.Api.Access;

/// <summary>
/// Client debts from the start date (REC-001 R-05): «Борги клієнтів: дата початку і початкові залишки» on «Права
/// доступу» (no defaults: only the director, who has every right); the client card's settlement is read with
/// «Контрагенти», like the rest of the card.
/// </summary>
internal static class ReceivablesAccess
{
    /// <summary>Change the start date and opening balances (PUT = Edit).</summary>
    public const string Settings = "access:receivables-settings";

    /// <summary>Read the start date: the settings page or the client card.</summary>
    public const string PolicyRead = "access:receivables-settings|counterparties";

    /// <summary>Read «Взаєморозрахунки» of a client card.</summary>
    public const string Settlement = "access:counterparties";
}
