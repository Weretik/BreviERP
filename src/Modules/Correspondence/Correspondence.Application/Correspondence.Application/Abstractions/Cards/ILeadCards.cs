namespace Correspondence.Application.Abstractions.Cards;

/// <param name="CustomerPublicId">The client the lead became.</param>
/// <param name="KeepinId">The KeepinCRM client the lead is.</param>
public sealed record LeadCard(LeadId Id, string Name, bool Open, Guid? CustomerPublicId, string? KeepinId,
    IReadOnlyList<string> Emails);

/// <summary>Leads of «Ліди» for letters (MAIL-001 R-04); adapter over Crm.</summary>
public interface ILeadCards
{
    Task<LeadCard?> FindAsync(LeadId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<LeadCard>> FindByEmailsAsync(IReadOnlyCollection<string> emails, CancellationToken cancellationToken);

    /// <summary>The leads that are this client.</summary>
    Task<IReadOnlyList<LeadCard>> FindOfCustomerAsync(CustomerCard customer, CancellationToken cancellationToken);
}
