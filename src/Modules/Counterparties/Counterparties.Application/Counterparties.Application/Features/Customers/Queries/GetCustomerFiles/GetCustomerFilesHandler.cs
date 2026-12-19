using ActivityLog.Contracts.Actors;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Application.Features.Customers.Shared.Specs;

namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;

/// <summary>
/// The «Файли» tab: a projection, never the write aggregate (CP-003 R-08). Every staff member with access to «Контрагенти»
/// sees the files of every client (R-07). Uploader names come from Identity at read time.
/// </summary>
public sealed class GetCustomerFilesHandler(
    ICustomerReadRepository customers,
    ICustomerFileReadRepository files,
    IActivityActorNames names) : IQueryHandler<GetCustomerFilesQuery, Result<IReadOnlyList<CustomerFileView>>>
{
    public async ValueTask<Result<IReadOnlyList<CustomerFileView>>> Handle(GetCustomerFilesQuery query,
        CancellationToken cancellationToken)
    {
        if (await customers.FirstOrDefaultAsync(new ExistingCustomerIdSpec(query.CustomerId), cancellationToken) is not { } id)
            return Result.NotFound();
        var rows = await files.ListAsync(new CustomerFilesSpec(id), cancellationToken);
        var authors = new Dictionary<int, string>();
        foreach (var userId in rows.Select(x => x.UploadedById).Distinct())
            authors[userId] = await names.FindAsync(userId, cancellationToken) ?? $"Користувач #{userId}";
        return Result.Success<IReadOnlyList<CustomerFileView>>(rows.Select(x => new CustomerFileView(x.PublicId, x.Name,
            x.ContentType, x.Bytes, x.UploadedAt, x.UploadedById, authors[x.UploadedById])).ToArray());
    }
}
