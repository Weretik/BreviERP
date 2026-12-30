using Crm.Application.Abstractions.Leads;
using Crm.Application.Features.Leads.Shared.Emails;

namespace Crm.Application.Features.Leads.Queries.GetLeadsByEmails;

/// <summary>
/// The addresses are inside free texts, so one projection of the leads that have an «@» at all is read and compared in
/// memory: a few thousand short rows.
/// </summary>
public sealed class GetLeadsByEmailsHandler(ILeadStore store)
    : IQueryHandler<GetLeadsByEmailsQuery, IReadOnlyList<LeadEmailRow>>
{
    public async ValueTask<IReadOnlyList<LeadEmailRow>> Handle(GetLeadsByEmailsQuery query,
        CancellationToken cancellationToken)
    {
        var wanted = query.Emails.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var rows = await store.Leads.AsNoTracking()
            .Where(x => (x.Email != null && x.Email.Contains("@")) || (x.Contacts != null && x.Contacts.Contains("@"))
                        || (x.WhomToCall != null && x.WhomToCall.Contains("@")))
            .Select(LeadEmailRow.Projection).ToListAsync(cancellationToken);
        return rows.Where(x => x.Emails.Any(wanted.Contains)).ToArray();
    }
}
