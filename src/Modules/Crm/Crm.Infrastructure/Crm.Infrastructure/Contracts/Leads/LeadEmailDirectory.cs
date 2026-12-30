using System.Globalization;
using Crm.Application.Features.Leads.Queries.GetCustomerLeadEmails;
using Crm.Application.Features.Leads.Queries.GetLeadEmails;
using Crm.Application.Features.Leads.Queries.GetLeadsByEmails;
using Crm.Application.Features.Leads.Shared.Emails;
using Crm.Contracts.Leads;
using Mediator;

namespace Crm.Infrastructure.Contracts.Leads;

/// <summary>Leads by e-mail for «Листування» through the lead queries (MAIL-001 R-04).</summary>
internal sealed class LeadEmailDirectory(ISender sender) : ILeadEmailDirectory
{
    public async Task<LeadEmailCard?> FindCardAsync(long id, CancellationToken cancellationToken) =>
        id > 0 && await sender.Send(new GetLeadEmailsQuery(id), cancellationToken) is { } row ? Card(row) : null;

    public async Task<IReadOnlyList<LeadEmailCard>> FindByEmailsAsync(IReadOnlyCollection<string> emails,
        CancellationToken cancellationToken) =>
        emails.Count == 0
            ? []
            : (await sender.Send(new GetLeadsByEmailsQuery(emails), cancellationToken)).Select(Card).ToArray();

    public async Task<IReadOnlyList<LeadEmailCard>> FindOfCustomerAsync(IReadOnlyCollection<Guid> customerPublicIds,
        IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken) =>
        (await sender.Send(new GetCustomerLeadEmailsQuery(customerPublicIds, keepinIds), cancellationToken)).Select(Card)
        .ToArray();

    private static LeadEmailCard Card(LeadEmailRow x) => new(x.Id, x.Company, x.Open, x.CustomerPublicId,
        x.KeepinCrmClientId?.ToString(CultureInfo.InvariantCulture), x.Emails);
}
