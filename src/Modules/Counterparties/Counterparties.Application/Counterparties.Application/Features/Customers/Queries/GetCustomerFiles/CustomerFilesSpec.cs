using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Files;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;

/// <summary>A file row before the uploader's name is added.</summary>
public sealed record CustomerFileRow(Guid PublicId, string Name, string ContentType, long Bytes, DateTimeOffset UploadedAt,
    int UploadedById);

/// <summary>A client's files that are not deleted, newest first, at most <see cref="Customer.MaxFiles"/>.</summary>
internal sealed class CustomerFilesSpec : Specification<CustomerFile, CustomerFileRow>
{
    public CustomerFilesSpec(CustomerId customerId)
    {
        Query.AsNoTracking().Where(x => x.CustomerId == customerId && x.DeletedAt == null)
            .OrderByDescending(x => x.UploadedAt).ThenByDescending(x => x.Id)
            .Take(Customer.MaxFiles);
        Query.Select(x => new CustomerFileRow(x.PublicId, x.Name, x.ContentType, x.Bytes, x.UploadedAt, x.UploadedBy.Value));
    }
}
