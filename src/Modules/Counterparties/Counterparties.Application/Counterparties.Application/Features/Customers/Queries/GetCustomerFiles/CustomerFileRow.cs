namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;

/// <summary>A file row before the uploader's name is added.</summary>
public sealed record CustomerFileRow(Guid PublicId, string Name, string ContentType, long Bytes, DateTimeOffset UploadedAt,
    int UploadedById);
