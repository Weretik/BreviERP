namespace Production.Application.Features.Orders.Shared.Items;

/// <summary>
/// «Опис» of an item as the print form «Завдання на виробництво» lays it out: what the Catalog model and the fabric say
/// about it, and «Збережена комплектація». The manager types none of it.
/// </summary>
/// <param name="Category">Read from the model name: «Куртка», «Штани», «Костюм куртка + брюки», else «Інше».</param>
/// <param name="Season">Season of the model («Літо», «Зима») saved with the item, else the current Catalog one; null
/// when the model card has none (the admin shows «Не вказано»).</param>
/// <param name="FabricComposition">«Склад» of the fabric from «Тканини», for example «100% бавовна»; null when not set.</param>
/// <param name="FabricDensity">«Щільність» of the fabric from «Тканини», g/m²; null when not set.</param>
/// <param name="CompositionConfirmed">
/// The Catalog model has a composition and the workshop has the fabric norm. False shows «Склад збереженого КП не
/// підтверджено»: the rows are then only what is known.
/// </param>
public sealed record ItemDescriptionResponse(
    string Category,
    string? Season,
    string? FabricComposition,
    string? FabricDensity,
    bool CompositionConfirmed,
    IReadOnlyList<ItemCompositionRowResponse> Composition);

/// <summary>A row of «Збережена комплектація».</summary>
/// <param name="Purpose">Верх, Підкладка, Утеплювач or Фліс.</param>
/// <param name="Color">Colour of the fabric for «Верх»; null for the other layers.</param>
/// <param name="NormPerItem">Metres (or the unit) per garment; null when the norm is not set.</param>
/// <param name="Plan">The norm × the item quantity; null when the norm is not set.</param>
/// <param name="Unit">Metre, Piece, Service or Kilogram.</param>
public sealed record ItemCompositionRowResponse(
    string Purpose, string? MaterialCode, string? MaterialName, string? Color, decimal? NormPerItem, decimal? Plan,
    string Unit);
