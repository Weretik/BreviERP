namespace Correspondence.Domain.Letters.Parts;

/// <summary>A file of a letter, a part of <see cref="Letter"/>. The file itself stays in Gmail (MAIL-001 D4).</summary>
public sealed class LetterAttachment
{
    public const int PartIdMaxLength = 50;
    public const int FileNameMaxLength = 300;
    public const int ContentTypeMaxLength = 150;
    public const string DefaultContentType = "application/octet-stream";

    private LetterAttachment()
    {
        PartId = string.Empty;
        FileName = string.Empty;
        ContentType = string.Empty;
    }

    internal LetterAttachment(string partId, string fileName, string contentType, long size, bool isInline)
    {
        PartId = partId;
        FileName = fileName;
        ContentType = contentType;
        Size = size;
        IsInline = isInline;
    }

    public string PartId { get; private set; }
    public string FileName { get; private set; }
    public string ContentType { get; private set; }
    public long Size { get; private set; }
    public bool IsInline { get; private set; }
}
