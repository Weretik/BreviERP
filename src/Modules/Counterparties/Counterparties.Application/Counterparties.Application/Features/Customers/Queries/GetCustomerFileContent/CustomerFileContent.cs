namespace Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;

/// <summary>
/// A file to send: its bytes when it is small enough to pass through the API, else the CDN address to redirect to
/// (CP-003 R-09).
/// </summary>
public sealed record CustomerFileContent(string Name, string ContentType, byte[]? Content, string? RedirectUrl)
{
    /// <summary>Bigger files go straight from the CDN, so the API never holds a 100 MB file in memory.</summary>
    public const long MaxStreamedBytes = 20 * 1024 * 1024;

    /// <summary>A PDF or a picture opens in the browser; anything else downloads.</summary>
    public bool Inline => ContentType == "application/pdf" || ContentType.StartsWith("image/", StringComparison.Ordinal);
}
