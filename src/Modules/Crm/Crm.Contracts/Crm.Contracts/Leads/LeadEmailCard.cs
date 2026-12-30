namespace Crm.Contracts.Leads;

/// <param name="Open">The lead is still worked with.</param>
/// <param name="CustomerPublicId">The client the lead was converted to, as saved at that moment.</param>
/// <param name="KeepinId">The KeepinCRM client the lead is linked to.</param>
/// <param name="Emails">Every e-mail written in the lead, lower case.</param>
public sealed record LeadEmailCard(
    long Id,
    string Company,
    bool Open,
    Guid? CustomerPublicId,
    string? KeepinId,
    IReadOnlyList<string> Emails);
