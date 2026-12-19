using Counterparties.Domain.Customers;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerPhones;

/// <summary>The phone channels as typed, of every contact (active or not; merged clients' contacts moved here).</summary>
internal sealed class CustomerPhonesSpec : SingleResultSpecification<Customer, List<string>>
{
    public CustomerPhonesSpec(Guid publicId)
    {
        Query.AsNoTracking().Where(x => x.PublicId == publicId);
        Query.Select(x => x.Contacts.SelectMany(c => c.Channels).Where(c => c.Kind == "phone")
            .Select(c => c.Value).ToList());
    }
}
