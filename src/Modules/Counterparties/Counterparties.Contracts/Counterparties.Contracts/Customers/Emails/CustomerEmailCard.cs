namespace Counterparties.Contracts.Customers.Emails;

/// <param name="InternalIds">The client first, then the clients merged into it.</param>
/// <param name="PublicIds">The public ids of the same clients.</param>
/// <param name="KeepinIds">The client's KeepinCRM ids.</param>
/// <param name="Emails">E-mails of every contact, lower case.</param>
public sealed record CustomerEmailCard(
    IReadOnlyList<long> InternalIds,
    IReadOnlyList<Guid> PublicIds,
    IReadOnlyList<string> KeepinIds,
    IReadOnlyList<string> Emails);
