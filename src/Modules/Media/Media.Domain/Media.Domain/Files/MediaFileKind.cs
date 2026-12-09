namespace Media.Domain.Files;

/// <summary>What a library file is: a photo (JPG, PNG, WebP) or a document (PDF, such as a model passport, CAT-020).</summary>
public enum MediaFileKind
{
    Photo = 1,
    Document = 2
}
