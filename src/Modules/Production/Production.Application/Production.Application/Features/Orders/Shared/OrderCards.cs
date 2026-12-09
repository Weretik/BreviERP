using Production.Application.Abstractions;
using Production.Domain.Orders;
using Production.Domain.Settings;
using Production.Application.Features.Orders.Queries.GetProductionEmbroideries;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Staff.Shared;
using Production.Application.Features.Orders.Shared.Items;
using Production.Application.Features.Orders.Shared.Responses;

namespace Production.Application.Features.Orders.Shared;

/// <summary>Builds the order card: the order with its files and the Telegram mark.</summary>
public sealed class OrderCards(IProductionDbContext db, IProductionTelegram telegram, EmbroideryLinks embroidery,
    ItemDescriptions descriptions)
{
    /// <summary>Orders with what the card needs; tracked, so a handler can change them.</summary>
    public IQueryable<ProductionOrder> Orders =>
        db.Orders.Include(x => x.Items).Include(x => x.Shipments).Where(x => x.DeletedAt == null);

    public async Task<ProductionOrderResponse> BuildAsync(ProductionOrder order, ProductionActor actor,
        CancellationToken cancellationToken)
    {
        var files = await db.OrderFiles.AsNoTracking()
            .Where(x => x.OrderId == order.Id && x.DeletedAt == null).ToListAsync(cancellationToken);
        var delivery = await db.TelegramDeliveries.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OrderId == order.Id, cancellationToken);
        var embroideries = await embroidery.ReadAsync(order, actor.UserId, cancellationToken);
        var described = await descriptions.ReadAsync(order, cancellationToken);
        return order.ToResponse(actor, files, delivery, await TelegramReadyAsync(cancellationToken), embroideries,
            described);
    }

    public async Task<bool> TelegramReadyAsync(CancellationToken cancellationToken)
    {
        var settings = await db.Settings.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == new WorkshopSettingsId(WorkshopSettings.SingletonId), cancellationToken);
        return telegram.IsConfigured && settings is { CanSendTelegram: true };
    }
}
