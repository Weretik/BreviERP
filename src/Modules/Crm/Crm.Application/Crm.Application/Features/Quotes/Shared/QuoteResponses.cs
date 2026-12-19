namespace Crm.Application.Features.Quotes.Shared;

public sealed record QuotePersonResponse(int UserId, string Name);

public sealed record QuoteSummaryResponse(
    long Id,
    string Number,
    string Kind,
    string Status,
    string InternalName,
    string? CompanyName,
    QuotePersonResponse Responsible,
    int ItemsCount,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastSentAt,
    int Version);

public sealed record QuotePageResponse(IReadOnlyList<QuoteSummaryResponse> Items, int Page, int PageSize, int Total);

public sealed record QuoteResponse(
    long Id,
    string Number,
    string Kind,
    string Status,
    string InternalName,
    Guid? CustomerPublicId,
    string? RecipientName,
    string? CompanyName,
    string? ClientComment,
    string? ManagerNote,
    QuotePersonResponse Author,
    QuotePersonResponse Responsible,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastSentAt,
    int Version,
    IReadOnlyList<QuoteItemResponse> Items,
    QuoteIntroductionResponse? Introduction);

/// <summary>A line of «Історія змін» (R-22).</summary>
public sealed record QuoteEventResponse(long Id, string Kind, DateTimeOffset At, QuotePersonResponse Actor,
    string? Details);

/// <summary>The fields of a «КП для знайомства»; null for a КП «під запит».</summary>
/// <param name="LetterSubject">The letter subject changed for this КП; null keeps the variant's.</param>
/// <param name="LetterBody">The letter text changed for this КП; null keeps the variant's.</param>
public sealed record QuoteIntroductionResponse(
    string Layout,
    string? RecipientEmail,
    string? LetterName,
    string? LetterSubject,
    string? LetterBody);

public sealed record QuoteItemResponse(
    long Id,
    string Kind,
    int? ProductId,
    string? Code,
    string Name,
    string? Subtitle,
    string? Description,
    string? SiteUrl,
    string? PhotoUrl,
    string? Season,
    string? SupplierUrl,
    IReadOnlyList<QuoteOptionResponse> Options,
    IReadOnlyList<QuoteItemLineResponse> Lines,
    long? EmbroideryCalculationId = null,
    string? SupplierName = null,
    QuoteDecorationResponse? Decoration = null,
    QuoteIncludedDecorationResponse? Included = null);

/// <summary>The «Вишивка» or «Нанесення» row of a `Decoration` item.</summary>
/// <param name="Kind">`Embroidery` or `Print`.</param>
/// <param name="Quantity">Optional pieces; never shown to the client, the row has no sum.</param>
/// <param name="UnitPrice">The price of one piece, the only price the client sees.</param>
public sealed record QuoteDecorationResponse(string Kind, int? Quantity, decimal UnitPrice);

/// <summary>
/// Embroidery and print included in the price of a product: their cost of one piece is added to every price the
/// client sees.
/// </summary>
public sealed record QuoteIncludedDecorationResponse(decimal? Embroidery, decimal? Print, decimal PerUnit);

/// <summary>An accessory, operation, service or extra fabric of a «Виріб з нуля».</summary>
public sealed record QuoteItemLineResponse(
    long Id, string Kind, int ReferenceId, string Name, string Unit, decimal Quantity, decimal? ManualMinutes,
    string? CostCode);

public sealed record QuoteOptionResponse(
    long Id,
    long? ArticleId,
    int? FabricId,
    string Title,
    string? Details,
    bool IsRecommended,
    QuotePriceResponse Retail,
    QuotePriceResponse Wholesale,
    QuotePriceResponse Large,
    string? ManualReason,
    string? ManualByName,
    DateTimeOffset? ManualAt,
    DateTimeOffset? PricesTakenAt,
    decimal? FabricMeters,
    IReadOnlyList<QuoteOptionFabricResponse> Fabrics,
    decimal? FullCost);

/// <summary>One fabric of a variant, summed in its price (R-26, R-27).</summary>
public sealed record QuoteOptionFabricResponse(int FabricId, string Name, decimal Meters);

/// <param name="Amount">What the client sees: the manual price, else the Catalog one.</param>
public sealed record QuotePriceResponse(decimal? Amount, decimal? Source, bool IsManual, bool Shown);

/// <summary>«Перерахувати за актуальними цінами»: what changes, what cannot be priced any more.</summary>
public sealed record QuoteRepriceReport(
    bool Applied,
    int Version,
    IReadOnlyList<QuoteRepriceChange> Changes,
    IReadOnlyList<QuoteRepriceProblem> Unavailable);

public sealed record QuoteRepriceChange(
    long OptionId,
    string ItemName,
    string OptionTitle,
    QuoteTierPricesResponse Before,
    QuoteTierPricesResponse After);

public sealed record QuoteRepriceProblem(long OptionId, string ItemName, string OptionTitle, string Reason);

public sealed record QuoteTierPricesResponse(decimal? Retail, decimal? Wholesale, decimal? Large);

public sealed record QuoteCatalogPageResponse(
    IReadOnlyList<QuoteCatalogProductResponse> Items, int Page, int PageSize, int Total);

/// <param name="Problem">Why the product cannot be added; null when it can.</param>
public sealed record QuoteCatalogProductResponse(
    int ProductId,
    string Kind,
    string? Code,
    string Name,
    string? Season,
    string? PhotoUrl,
    string? Description,
    QuoteTierPricesResponse? Prices,
    string? Problem,
    IReadOnlyList<QuoteCatalogVariantResponse> Variants);

/// <param name="Problem">Why the variant cannot be added; null when it can.</param>
public sealed record QuoteCatalogVariantResponse(
    long ArticleId,
    string Sku,
    string Title,
    string? FabricInfo,
    QuoteTierPricesResponse? Prices,
    string? Problem,
    int? FabricId = null);

public sealed record QuoteStaffResponse(int UserId, string Name, string? Email);

/// <summary>
/// The manager line under a КП fabric (R-31): composition, density, price per metre and supplier. Not in the PDF.
/// </summary>
public sealed record QuoteFabricFactsResponse(
    int FabricId,
    string Name,
    string? Composition,
    string? Density,
    decimal PricePerMeter,
    int? SupplierId,
    string? SupplierName);

/// <summary>«Видалити старий архів» (R-23).</summary>
/// <param name="Deleted">КП deleted with their items and history.</param>
/// <param name="Returned">КП kept by a production order; they are back in the list.</param>
public sealed record LegacyArchivePurgeResponse(int Deleted, int Returned);

/// <summary>КП left from the removed «Архів» (R-23).</summary>
public sealed record LegacyArchivedQuotesResponse(int Count);

/// <summary>A photo uploaded for one КП item (R-34).</summary>
public sealed record QuotePhotoResponse(string Url);

/// <summary>«КП за місяць» (DESK-001): КП created and sent in a Kyiv period, and the same per responsible person.</summary>
public sealed record QuotePeriodResponse(
    DateOnly From,
    DateOnly To,
    int Created,
    int Sent,
    IReadOnlyList<QuotePeriodManagerResponse> Managers);

public sealed record QuotePeriodManagerResponse(QuotePersonResponse Manager, int Created, int Sent);
