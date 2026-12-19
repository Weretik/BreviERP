using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Application.Features.Customers.Shared.Specs;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;

/// <summary>
/// The bytes of a client file with its own name, through the API so the access check applies; a file over
/// <see cref="CustomerFileContent.MaxStreamedBytes"/> is a redirect to its CDN address (CP-003 R-09).
/// </summary>
public sealed class GetCustomerFileContentHandler(
    ICustomerReadRepository customers,
    ICustomerFileReadRepository files,
    ICustomerFileStorage storage) : IQueryHandler<GetCustomerFileContentQuery, Result<CustomerFileContent>>
{
    public async ValueTask<Result<CustomerFileContent>> Handle(GetCustomerFileContentQuery query,
        CancellationToken cancellationToken)
    {
        if (await customers.FirstOrDefaultAsync(new ExistingCustomerIdSpec(query.CustomerId), cancellationToken) is not { } id)
            return Result.NotFound();
        if (await files.FirstOrDefaultAsync(new CustomerFileSourceSpec(id, query.FileId), cancellationToken) is not { } file)
            return Result.NotFound();
        if (file.Bytes > CustomerFileContent.MaxStreamedBytes)
            return storage.PublicUrl(file.StorageKey) is { } url
                ? new CustomerFileContent(file.Name, file.ContentType, null, url)
                : Result.NotFound();
        var bytes = await storage.DownloadAsync(file.StorageKey, cancellationToken);
        return new CustomerFileContent(file.Name, file.ContentType, bytes, null);
    }
}
