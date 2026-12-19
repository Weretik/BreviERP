namespace Crm.Application.Features.Quotes.Shared;

/// <summary>
/// The whole editable content of a КП. Catalog prices are never taken from the client: a new row gets them from the
/// Catalog, an existing row keeps its own. Only PPE rows carry manual prices.
/// </summary>
/// <param name="Version">The version the editor loaded; ignored on create.</param>
/// <param name="CustomerPublicId">The client chosen from the list; null for a name typed by hand (CARD-001 R-02).</param>
/// <param name="RequestId">Create only: new for every form; a repeat with the same id returns the same КП.</param>
public sealed record SaveQuoteInput(
    int Version,
    string InternalName,
    Guid? CustomerPublicId,
    string? RecipientName,
    string? CompanyName,
    string? ClientComment,
    string? ManagerNote,
    IReadOnlyList<QuoteItemInput> Items,
    Guid? RequestId = null);

/// <param name="Id">The saved item, or null for a new one.</param>
/// <param name="Kind">
/// `Sewing`, `Ppe`, `OneOffPpe`, `CustomSewing`, `Embroidery` (a saved one only: new ones come from «Додати в КП») or
/// `Decoration` (a «Вишивка» or «Нанесення» row).
/// </param>
/// <param name="ProductId">The Catalog product; for a «Виріб з нуля» the model whose composition was changed, or null.</param>
/// <param name="Name">Required for a one-off PPE and a «Виріб з нуля»; ignored for Catalog items.</param>
/// <param name="SupplierName">«Постачальник» of a one-off PPE: picked from the suppliers or typed; manager only.</param>
/// <param name="Lines">The composition of a «Виріб з нуля»; null for other items.</param>
/// <param name="Decoration">The row of a `Decoration` item; null for other items.</param>
/// <param name="Included">Embroidery and print included in the price of a product; null when none.</param>
public sealed record QuoteItemInput(
    long? Id,
    string Kind,
    int? ProductId,
    string? Name,
    string? Description,
    string? PhotoUrl,
    string? SupplierUrl,
    IReadOnlyList<QuoteOptionInput> Options,
    IReadOnlyList<QuoteItemLineInput>? Lines = null,
    string? SupplierName = null,
    QuoteDecorationInput? Decoration = null,
    QuoteIncludedDecorationInput? Included = null);

/// <summary>A «Вишивка» or «Нанесення» row (QTE-001 R-37).</summary>
/// <param name="Kind">`Embroidery` («Вишивка») or `Print` («Нанесення»).</param>
/// <param name="Quantity">Optional pieces, from 1; the client never sees it and the row has no sum.</param>
/// <param name="UnitPrice">The price of one piece, typed by the manager.</param>
public sealed record QuoteDecorationInput(string Kind, int? Quantity, decimal UnitPrice);

/// <summary>Embroidery and print included in the price of a product (QTE-001 R-38).</summary>
/// <param name="Embroidery">The embroidery cost of one piece; null when there is none.</param>
/// <param name="Print">The print («шовкографія») cost of one piece; null when there is none.</param>
public sealed record QuoteIncludedDecorationInput(decimal? Embroidery, decimal? Print);

/// <param name="Kind">`Accessory`, `Operation`, `Service` or `Fabric` (an extra shared fabric).</param>
/// <param name="ReferenceId">Reference garment accessory, operation or fabric; 0 for a service.</param>
/// <param name="ManualMinutes">Minutes of an operation without a fixed norm.</param>
/// <param name="CostCode">The Reference other-cost code of a service.</param>
public sealed record QuoteItemLineInput(
    string Kind, int ReferenceId, decimal Quantity, decimal? ManualMinutes, string? CostCode = null);

/// <param name="Id">The saved row, or null for a new one.</param>
/// <param name="ArticleId">The fabric variant of a sewing model.</param>
/// <param name="ManualReason">Required when a PPE price differs from the Catalog one.</param>
/// <param name="Fabrics">
/// The fabrics of a «Виріб з нуля» variant, summed in its price (R-26), or the one fabric of a model row in another
/// fabric (R-27); null for a Catalog variant and a PPE.
/// </param>
public sealed record QuoteOptionInput(
    long? Id,
    long? ArticleId,
    bool IsRecommended,
    QuotePriceInput Retail,
    QuotePriceInput Wholesale,
    QuotePriceInput Large,
    string? ManualReason,
    IReadOnlyList<QuoteOptionFabricInput>? Fabrics = null);

/// <param name="FabricId">Reference fabric.</param>
/// <param name="Meters">Metres of that fabric in one product.</param>
public sealed record QuoteOptionFabricInput(int FabricId, decimal Meters);

/// <param name="Manual">A manual price (PPE, one-off PPE); null keeps the Catalog price.</param>
public sealed record QuotePriceInput(bool Shown, decimal? Manual);
