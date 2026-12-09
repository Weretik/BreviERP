namespace Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

/// <summary>
/// Links uploaded PDF passports to sewing models by the site article numbers in their file names (CAT-020 R-09).
/// Without <paramref name="ReplaceExisting"/> a model that has another passport keeps it. Idempotent by state: a
/// repeat reports «alreadyLinked» and changes nothing.
/// </summary>
public sealed record AutoLinkSewingPassportsCommand(IReadOnlyList<PassportFileInput> Files, bool ReplaceExisting)
    : ICommand<Result<PassportLinkReport>>
{
    public const int MaxFiles = 200;
}

/// <param name="FileName">The original file name, for example «ВЕРДЕ 246-247 — паспорт моделі.pdf».</param>
public sealed record PassportFileInput(int MediaFileId, string FileName);
