namespace Crm.Contracts.Leads;

/// <summary>Leads by e-mail address, for a module that finds a lead's letters (MAIL-001 R-04).</summary>
public interface ILeadEmailDirectory
{
    Task<LeadEmailCard?> FindCardAsync(long id, CancellationToken cancellationToken);

    /// <summary>Every lead, open or closed, that has one of <paramref name="emails"/>; letter case is ignored.</summary>
    Task<IReadOnlyList<LeadEmailCard>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken);

    /// <summary>The leads that became one of these clients or are the same KeepinCRM clients.</summary>
    Task<IReadOnlyList<LeadEmailCard>> FindOfCustomerAsync(IReadOnlyCollection<Guid> customerPublicIds,
        IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken);
}
