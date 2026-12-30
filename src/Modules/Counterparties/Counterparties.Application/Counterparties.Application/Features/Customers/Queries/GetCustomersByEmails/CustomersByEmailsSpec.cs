using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomersByEmails;

internal sealed record CustomerWithEmails(Guid PublicId, string Name, bool Active, List<string> Emails);

/// <summary>Clients with an e-mail channel among these normalized values (the index on NormalizedValue).</summary>
internal sealed class CustomersByEmailsSpec : Specification<Customer, CustomerWithEmails>
{
    public CustomersByEmailsSpec(List<string> normalized)
    {
        Query.AsNoTracking().Where(x => x.MergedIntoId == null
            && x.Contacts.Any(c => c.Channels.Any(v => v.Kind == "email" && normalized.Contains(v.NormalizedValue))));
        Query.Select(x => new CustomerWithEmails(x.PublicId, x.DisplayName, x.Active,
            x.Contacts.SelectMany(c => c.Channels)
                .Where(v => v.Kind == "email" && normalized.Contains(v.NormalizedValue))
                .Select(v => v.NormalizedValue).ToList()));
    }
}
