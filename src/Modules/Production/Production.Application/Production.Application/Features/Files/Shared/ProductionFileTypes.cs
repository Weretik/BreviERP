namespace Production.Application.Features.Files.Shared;

/// <summary>
/// «Фото» and «Документи» of «Файли виробничих завдань»: a picture is any <c>image/*</c> file, everything else is a
/// document. Only a PDF or a raster picture is read through the API for the viewer; other files (an HTML page, an SVG,
/// a spreadsheet) open by their CDN link, so nothing active is ever served from the API origin.
/// </summary>
public static class ProductionFileTypes
{
    public const string Image = "image";
    public const string Document = "document";
    public const string ImagePrefix = "image/";

    private static readonly HashSet<string> Viewable = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/jpeg", "image/png", "image/webp", "image/gif"
    };

    public static bool IsKnown(string? type) => type is null or Image or Document;

    public static bool IsViewable(string contentType) => Viewable.Contains(contentType);
}
