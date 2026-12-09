namespace Catalog.Api.Endpoints.Passports.AutoLinkSewingPassports;

/// <param name="Files">Uploaded PDF passports with their original names (1–200).</param>
/// <param name="ReplaceExisting">Replace the passport of a model that already has another one.</param>
public sealed record AutoLinkSewingPassportsRequest(IReadOnlyList<AutoLinkSewingPassportFile> Files, bool ReplaceExisting);

/// <param name="FileName">The original name, for example «ВЕРДЕ 246-247 — паспорт моделі.pdf».</param>
public sealed record AutoLinkSewingPassportFile(int MediaFileId, string FileName);
