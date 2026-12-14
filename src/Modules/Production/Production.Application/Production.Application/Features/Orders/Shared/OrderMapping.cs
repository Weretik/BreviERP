using Production.Domain.FabricNorms;
using Production.Domain.Orders;
using Production.Application.Features.FabricNorms.Shared;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Orders.Shared.Validation;
using Production.Application.Features.Staff.Shared;
using Production.Domain.Orders.Enums;
using Production.Domain.Orders.ValueObjects;
using Production.Application.Features.Orders.Shared.Items;
using Production.Application.Features.Orders.Shared.Responses;

namespace Production.Application.Features.Orders.Shared;

internal static class OrderMapping
{
    /// <summary>The main and additional fabric colours of an item, as picked from «Кольори».</summary>
    public static IEnumerable<string> Colors(this ProductionItemDetailsInput input) =>
        (input.AdditionalColors ?? []).Prepend(input.MainColor);

    /// <param name="embroideryNumbers">«ВШ-…» of the linked calculations; a link not in it is dropped.</param>
    public static ItemDetails ToDetails(this ProductionItemDetailsInput input,
        IReadOnlyDictionary<long, string>? embroideryNumbers = null) => new(
        input.Quantity, input.DueDate, input.MainColor, input.AdditionalColors ?? [], input.SizesText,
        input.TechnicalChanges, input.Comment,
        (input.Applications ?? []).Select(x =>
        {
            var number = x.EmbroideryCalculationId is { } id ? embroideryNumbers?.GetValueOrDefault(id) : null;
            return ItemApplication.Create(Enum.Parse<ItemApplicationKind>(x.Kind, ignoreCase: true), x.Place,
                x.Description, x.Color, number is null ? null : x.EmbroideryCalculationId, number);
        }).ToArray());

    /// <param name="telegramReady">The workshop group is set and the bot has its token.</param>
    /// <param name="embroideries">The linked «Ціна вишивки» calculations as they are now.</param>
    /// <param name="descriptions">«Опис» of the items by item id; an item not in it has none.</param>
    public static ProductionOrderResponse ToResponse(this ProductionOrder order, ProductionActor actor,
        IReadOnlyList<ProductionOrderFile> files, ProductionTelegramDelivery? delivery, bool telegramReady,
        IReadOnlyDictionary<long, ProductionEmbroideryResponse>? embroideries = null,
        IReadOnlyDictionary<int, ItemDescriptionResponse>? descriptions = null)
    {
        var canEdit = actor.CanEdit(order);
        var canTrack = actor.CanTrack(order);
        return new ProductionOrderResponse(
            order.Id.Value, order.Number, order.Status.ToString(), order.ClientName, order.QuoteId?.Value, order.QuoteNumber,
            order.ManagerName, order.OrderDate, order.Comment,
            actor.SeesReportPrice ? order.PriceTier?.ToString() : null,
            order.LegacyId is not null, order.CopiedFromOrderId?.Value, order.CreatedAt, order.CreatedByName,
            order.UpdatedAt, order.Version, order.CancelReason,
            new ProductionOrderPermissions(canEdit, actor.CanCreate && !order.IsDeleted, actor.CanDelete,
                actor.SeesSewingRate, actor.SeesReportPrice, canTrack, canTrack && order.IsFullyShipped, canEdit,
                actor.CanReopen(order), canEdit,
                canEdit && delivery is not { CanSend: false } && telegramReady),
            order.Items.OrderBy(x => x.Position)
                .Select(x => x.ToResponse(order, actor, embroideries, descriptions)).ToArray(),
            files.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).Select(x => x.ToResponse()).ToArray(),
            new ProductionTelegramResponse(
                (delivery?.Status ?? TelegramDeliveryStatus.NotSent).ToString(), delivery?.SentAt,
                delivery?.SentByName, delivery?.LastError, telegramReady));
    }

    public static ProductionFileResponse ToResponse(this ProductionOrderFile file) => new(
        file.Id, file.ItemId?.Value, file.Kind.ToString(), file.Name, file.ContentType, file.Bytes, file.Url,
        file.StorageKey is null, file.CreatedByName, file.CreatedAt);

    public static ProductionItemResponse ToResponse(this ProductionItem item, ProductionOrder order,
        ProductionActor actor, IReadOnlyDictionary<long, ProductionEmbroideryResponse>? embroideries = null,
        IReadOnlyDictionary<int, ItemDescriptionResponse>? descriptions = null) => new(
        item.Id.Value, item.Position, item.ModelCode, item.ModelName, item.FabricCode, item.FabricName, item.Quantity,
        item.DueDate, item.MainColor, item.AdditionalColors.ToArray(), item.SizesText, item.TechnicalChanges,
        item.Comment,
        item.Applications.Select(x => new ItemApplicationResponse(x.Kind.ToString(), x.Place, x.Description, x.Color,
                x.EmbroideryCalculationId, x.EmbroideryNumber,
                x.EmbroideryCalculationId is { } id ? embroideries?.GetValueOrDefault(id) : null))
            .ToArray(),
        item.PlannedFabricMeters,
        actor.SeesSewingRate ? item.SewingRate : null,
        actor.SeesReportPrice ? item.ReportUnitPrice : null,
        item.Stages.Select(x => x.ToString()).ToArray(),
        item.CurrentStage.ToString(),
        order.ShippedQuantity(item.Id),
        order.Shipments.Where(x => x.ItemId == item.Id).OrderBy(x => x.ShippedOn).ThenBy(x => x.Id)
            .Select(x => new ProductionShipmentResponse(x.Id, x.Quantity, x.ShippedOn, x.Comment, x.CreatedByName,
                x.CreatedAt))
            .ToArray(),
        order.IsShipmentUnconfirmed(item.Id),
        descriptions?.GetValueOrDefault(item.Id.Value));

    public static ProductionOrderChangeResponse ToResponse(this ProductionOrderChange change) => new(
        change.Id, change.ItemId?.Value, change.ItemName, change.Field, change.Before, change.After, change.ActorName,
        change.At);

    public static FabricNormInput? ToNormInput(this ModelFabricNorm? norm) => norm?.Values.ToInput();
}
