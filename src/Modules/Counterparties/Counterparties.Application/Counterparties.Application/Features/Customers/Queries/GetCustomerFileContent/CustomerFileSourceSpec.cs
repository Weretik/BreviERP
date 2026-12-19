using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers.Files;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;

/// <summary>Where a not deleted file of the client is stored.</summary>
public sealed record CustomerFileSource(string Name, string ContentType, long Bytes, string StorageKey);

/// <summary>A file of this client only: a file id of another client is not found.</summary>
internal sealed class CustomerFileSourceSpec : SingleResultSpecification<CustomerFile, CustomerFileSource>
{
    public CustomerFileSourceSpec(CustomerId customerId, Guid fileId)
    {
        Query.AsNoTracking().Where(x => x.CustomerId == customerId && x.PublicId == fileId && x.DeletedAt == null);
        Query.Select(x => new CustomerFileSource(x.Name, x.ContentType, x.Bytes, x.StorageKey));
    }
}
