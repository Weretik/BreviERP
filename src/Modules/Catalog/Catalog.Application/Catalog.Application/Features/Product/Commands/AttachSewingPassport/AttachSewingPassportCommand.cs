using Catalog.Application.Features.Product.Shared.Passports;

namespace Catalog.Application.Features.Product.Commands.AttachSewingPassport;

/// <summary>Attaches or replaces the PDF passport of a sewing model (CAT-020 R-06); a repeat changes nothing.</summary>
public sealed record AttachSewingPassportCommand(int ProductId, int MediaFileId) : ICommand<Result<SewingPassportResponse>>;
