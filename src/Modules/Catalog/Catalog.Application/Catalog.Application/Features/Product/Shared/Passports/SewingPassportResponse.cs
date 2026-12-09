using Catalog.Application.Abstractions.Media;

namespace Catalog.Application.Features.Product.Shared.Passports;

/// <summary>
/// The passport of a sewing model (CAT-020). <paramref name="MediaFileId"/> is null when the model has none;
/// <paramref name="Missing"/> is true when the model points to a library file that is gone.
/// <paramref name="ContentUrl"/> streams the PDF from the API for pdf.js.
/// </summary>
public sealed record SewingPassportResponse(
    int ProductId,
    int? MediaFileId,
    string? FileName,
    string? PublicUrl,
    string? ContentUrl,
    int? PageCount,
    bool Missing)
{
    public static SewingPassportResponse None(int productId) => new(productId, null, null, null, null, null, false);

    public static SewingPassportResponse From(int productId, int? mediaFileId, IReadOnlyDictionary<int, ProductMediaFile> files)
    {
        if (mediaFileId is not { } id) return None(productId);
        return files.TryGetValue(id, out var file)
            ? new SewingPassportResponse(productId, id, file.FileName, file.PublicUrl, file.ContentUrl, file.PageCount, false)
            : new SewingPassportResponse(productId, id, null, null, null, null, true);
    }
}

/// <summary>Ukrainian answers of the passport use cases.</summary>
internal static class PassportMessages
{
    public const string NotADocument = "Паспорт моделі — лише PDF-документ з бібліотеки.";

    public static string FileNotFound(int mediaFileId) => $"Файл {mediaFileId} не знайдено в медіатеці.";
}
