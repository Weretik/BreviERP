namespace Counterparties.Application.Abstractions.Customers.Files;

/// <summary>A file of a client card as the «Файли» tab shows it (CP-003).</summary>
/// <param name="UploadedByName">From Identity at read time; «Користувач #id» for an account without a name.</param>
public sealed record CustomerFileView(Guid PublicId, string Name, string ContentType, long Bytes, DateTimeOffset UploadedAt,
    int UploadedById, string UploadedByName);
