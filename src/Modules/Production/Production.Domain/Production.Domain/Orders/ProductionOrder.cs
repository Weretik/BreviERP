using BuildingBlocks.Domain;
using BuildingBlocks.Domain.Identifiers.Orders;
using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Domain.Results;
using System.Globalization;
using Production.Domain.Orders.Enums;
using Production.Domain.Orders.Errors;
using Production.Domain.Orders.Events;
using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Entity;
using Production.Domain.Orders.Rules;
using Production.Domain.Orders.ValueObjects;
using Production.Domain.Work;

namespace Production.Domain.Orders;

/// <summary>
/// «Виробниче завдання»: what the workshop sews for one КП. The manager creates it from their КП «під запит» («Передати в
/// цех»); the client, manager and every item are copied then. <see cref="CreateRequestId"/> makes a repeated press of
/// the button return the same order instead of a duplicate.
/// </summary>
public sealed class ProductionOrder : DomainEventSource, IAggregateRoot
{
    public const int ClientMaxLength = 300;
    public const int PersonMaxLength = 200;
    public const int QuoteNumberMaxLength = 40;
    public const int CommentMaxLength = 4000;
    public const int LegacyIdMaxLength = 64;
    public const int MaxItems = 100;
    public const int CancelReasonMaxLength = 1000;

    private readonly List<ProductionItem> _items = [];
    private readonly List<ProductionOrderChange> _newChanges = [];
    private readonly List<ProductionShipment> _shipments = [];
    private readonly List<ProductionOrderFile> _files = [];

    private ProductionOrder() { }

    /// <summary>A new order «Нове»; the header and the number of items are checked as rules.</summary>
    public static DomainResult<ProductionOrder> Create(int number, OrderOrigin origin, OrderHeader header,
        ReportPriceTier? priceTier, IEnumerable<ProductionItem> items, string actorName, DateTimeOffset now)
    {
        var list = items.ToList();
        var valid = DomainResult.Combine(CheckHeader(header),
            DomainResult.Ensure(list.Count is > 0 and <= MaxItems, ProductionOrderErrors.ItemsCount));
        return valid.IsFailure ? valid.Error! : new ProductionOrder(number, origin, header, priceTier, list, actorName, now);
    }

    private ProductionOrder(int number, OrderOrigin origin, OrderHeader header, ReportPriceTier? priceTier,
        IEnumerable<ProductionItem> items, string actorName, DateTimeOffset now)
    {
        Number = number;
        QuoteId = origin.QuoteId;
        QuoteNumber = OrderText.Optional(origin.QuoteNumber, QuoteNumberMaxLength);
        CustomerId = origin.CustomerId;
        ManagerUserId = origin.ManagerUserId;
        ManagerName = OrderText.Required(origin.ManagerName, PersonMaxLength);
        CreateRequestId = origin.Request?.Id;
        CreateRequestHash = origin.Request?.Hash;
        LegacyId = OrderText.Optional(origin.LegacyId, LegacyIdMaxLength);
        CopiedFromOrderId = origin.CopiedFromOrderId;
        PriceTier = priceTier;
        Status = ProductionOrderStatus.New;
        ApplyHeader(header);
        _items.AddRange(items);
        CreatedAt = now;
        CreatedByName = OrderText.Required(actorName, PersonMaxLength);
        UpdatedAt = now;
        Version = 1;
        Raise(new ProductionOrderRecorded(this, ProductionOrderActivity.Created, []));
    }

    public ProductionOrderId Id { get; private set; }

    /// <summary>Order number shown to people; the old app's numbers are kept on transfer.</summary>
    public int Number { get; private set; }

    /// <summary>A new order that lost its number to another order saved first takes the next one.</summary>
    public void TakeNumber(int number)
    {
        if (Id != new ProductionOrderId(0)) throw new InvalidOperationException("A saved order keeps its number.");
        Number = number;
    }

    /// <summary>The Crm КП; null for an order moved from the old app, which keeps only <see cref="QuoteNumber"/>.</summary>
    public QuoteId? QuoteId { get; private set; }

    public string? QuoteNumber { get; private set; }
    public CustomerId? CustomerId { get; private set; }

    /// <summary>The client as the workshop sees it; may differ from the КП (another company name for this order).</summary>
    public string ClientName { get; private set; } = null!;

    public UserId? ManagerUserId { get; private set; }
    public string ManagerName { get; private set; } = null!;
    public ProductionOrderStatus Status { get; private set; }

    /// <summary>«Дата створення» the manager gives the order; it may be earlier than the record.</summary>
    public DateOnly OrderDate { get; private set; }

    public string? Comment { get; private set; }
    public ReportPriceTier? PriceTier { get; private set; }
    public Guid? CreateRequestId { get; private set; }
    /// <summary>Hash of what the create request asked for; a repeat with other data answers 409.</summary>
    public string? CreateRequestHash { get; private set; }

    /// <summary>Id of the order in the old «Цех»; null for orders made in Brevi.</summary>
    public string? LegacyId { get; private set; }

    public ProductionOrderId? CopiedFromOrderId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public string CreatedByName { get; private set; } = null!;
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public int Version { get; private set; }

    /// <summary>
    /// Moves with every work recorded within the plan, so two people cannot take the same pieces left at once. It is not
    /// <see cref="Version"/>: recording work must not make the open order forms of other people stale.
    /// </summary>
    public int WorkVersion { get; private set; }

    /// <summary>Why the order was cancelled; null unless it is «Скасоване».</summary>
    public string? CancelReason { get; private set; }

    public IReadOnlyList<ProductionItem> Items => _items;

    public IReadOnlyList<ProductionShipment> Shipments => _shipments;

    /// <summary>
    /// Pieces of an item that left. A «Закрите» order left in full, so its items count whole even when an old order of
    /// the «Цех» came over without shipments (PRD-D76); no shipment is made up for them.
    /// </summary>
    public int ShippedQuantity(ProductionItemId itemId) => Status == ProductionOrderStatus.Closed
        ? Item(itemId).Quantity
        : _shipments.Where(x => x.ItemId == itemId).Sum(x => x.Quantity);

    /// <summary>
    /// «Кількість не підтверджена» (PRD-D76): the item stands at «Фактично відвантажено» (an old order of the «Цех» kept
    /// only the stage) but no shipment says how many pieces left.
    /// </summary>
    public bool IsShipmentUnconfirmed(ProductionItemId itemId) =>
        Item(itemId).CurrentStage >= ProductionStage.Shipped && ShippedQuantity(itemId) == 0;

    /// <summary>Every item is shipped in full, so the order may be closed.</summary>
    public bool IsFullyShipped => _items.All(x => ShippedQuantity(x.Id) >= x.Quantity);

    /// <summary>History lines added in this change; saved ones are read by a separate query.</summary>
    /// <summary>
    /// History lines this change adds. The saved history is its own records (read through <c>OrderChanges</c>) and is
    /// never loaded with the order, because it grows with every edit.
    /// </summary>
    public IReadOnlyList<ProductionOrderChange> NewChanges => _newChanges;

    public bool IsDeleted => DeletedAt is not null;

    /// <summary>Sets the status of an order moved from the old app.</summary>
    public void SetTransferredStatus(ProductionOrderStatus status) => Status = status;

    /// <summary>
    /// Replaces the header and the details of the given items; every changed field becomes a history line. Items
    /// keep their source from the КП.
    /// </summary>
    /// <returns>False when nothing changed.</returns>
    public DomainResult<bool> Update(OrderHeader header, IReadOnlyDictionary<int, ItemUpdate> items, string actorName,
        DateTimeOffset now)
    {
        var valid = DomainResult.Combine([CheckHeader(header),
            .. _items.Where(x => items.ContainsKey(x.Id.Value)).Select(x => ProductionItem.Check(items[x.Id.Value].Details))]);
        if (valid.IsFailure) return valid.Error!;
        var before = _newChanges.Count;
        Track(null, null, "Клієнт", ClientName, OrderText.Required(header.ClientName, ClientMaxLength), actorName, now);
        Track(null, null, "Дата створення", Format(OrderDate), Format(header.OrderDate), actorName, now);
        Track(null, null, "Коментар", Comment, OrderText.Optional(header.Comment, CommentMaxLength), actorName, now);
        ApplyHeader(header);

        foreach (var item in _items)
        {
            if (!items.TryGetValue(item.Id.Value, out var update)) continue;
            var old = item.Details;
            var next = update.Details;
            var name = item.ModelName;
            Track(item.Id, name, "Кількість", old.Quantity.ToString(CultureInfo.InvariantCulture),
                next.Quantity.ToString(CultureInfo.InvariantCulture), actorName, now);
            Track(item.Id, name, "Готово до", Format(old.DueDate), Format(next.DueDate), actorName, now);
            Track(item.Id, name, "Основний колір", old.MainColor, next.MainColor.Trim(), actorName, now);
            Track(item.Id, name, "Додаткові кольори", Join(old.AdditionalColors), Join(Clean(next.AdditionalColors)),
                actorName, now);
            Track(item.Id, name, "Розміри", old.SizesText, OrderText.Optional(next.SizesText, ProductionItem.LongTextMaxLength),
                actorName, now);
            Track(item.Id, name, "Технічні зміни", old.TechnicalChanges,
                OrderText.Optional(next.TechnicalChanges, ProductionItem.LongTextMaxLength), actorName, now);
            Track(item.Id, name, "Коментар", old.Comment, OrderText.Optional(next.Comment, ProductionItem.LongTextMaxLength),
                actorName, now);
            Track(item.Id, name, "Нанесення", Describe(old.Applications), Describe(next.Applications), actorName, now);
            // The plan follows the quantity and colours; work, issues and shipments already made stay (PRD-D75).
            Track(item.Id, name, "Плановий розхід тканини, м", Money(item.PlannedFabricMeters),
                Money(update.PlannedFabricMeters), actorName, now);
            item.Update(next, update.PlannedFabricMeters);
            if (update.ChangesSewingRate)
            {
                Track(item.Id, name, "Розцінка пошиття", Money(item.SewingRate), Money(update.SewingRate), actorName, now);
                item.SetSewingRate(update.SewingRate);
            }
        }

        if (_newChanges.Count == before) return false;
        Publish(ProductionOrderActivity.Changed, before);
        Touch(now);
        return true;
    }

    /// <summary>«Видалити»: the order leaves every list; its history stays.</summary>
    public void Delete(string actorName, DateTimeOffset now)
    {
        if (IsDeleted) return;
        DeletedAt = now;
        _newChanges.Add(new ProductionOrderChange(null, null, "Видалено", null, "Так", actorName, now));
        Raise(new ProductionOrderRecorded(this, ProductionOrderActivity.Deleted, []));
        Touch(now);
    }

    /// <returns>False when the stages did not change.</returns>
    public DomainResult<bool> SetItemStages(ProductionItemId itemId, IEnumerable<ProductionStage> stages, string actorName,
        DateTimeOffset now)
    {
        var from = _newChanges.Count;
        var changed = Stages(itemId, stages, actorName, now);
        if (changed.IsSuccess && changed.Value) Publish(ProductionOrderActivity.StagesChanged, from);
        return changed;
    }

    private DomainResult<bool> Stages(ProductionItemId itemId, IEnumerable<ProductionStage> stages, string actorName,
        DateTimeOffset now)
    {
        if (FindItem(itemId) is not { } item) return ProductionOrderErrors.ItemNotInOrder();
        var before = ProductionStages.Describe(item.Stages);
        if (!item.SetStages(stages)) return false;
        _newChanges.Add(new ProductionOrderChange(item.Id, item.ModelName, "Етапи", before,
            ProductionStages.Describe(item.Stages), actorName, now));
        Touch(now);
        return true;
    }

    /// <summary>
    /// «Додати роботу» (PRD-D35): work never goes beyond the pieces of the item left to sew or to cut, unless it is
    /// marked «понад план» with a reason; such work does not count to the plan. <paramref name="done"/> is what the saved
    /// records of the item already count.
    /// </summary>
    public DomainResult<ProductionWork> RecordWork(ProductionItemId itemId, WorkDone done, WorkEntry entry,
        string actorName, DateTimeOffset now, RequestKey? request = null)
    {
        if (Status != ProductionOrderStatus.New) return ProductionOrderErrors.NotNew();
        if (FindItem(itemId) is not { } item) return ProductionOrderErrors.ItemNotInOrder();
        var work = ProductionWork.Record(Id, item, entry, actorName, now, request);
        if (work.IsFailure || entry.OverPlan) return work;
        var left = done.Left(entry.Kind, item.Quantity);
        if (entry.Quantity > left) return ProductionWorkErrors.MoreThanLeft(entry.Kind, left, item.Quantity);
        WorkVersion++;
        return work;
    }

    /// <summary>Quantity still to ship for an item.</summary>
    public int RemainingToShip(ProductionItemId itemId) => Item(itemId).Quantity - ShippedQuantity(itemId);

    /// <summary>
    /// «Відвантажити»: part of an item goes to the client. When the item is shipped in full, «Фактично відвантажено»
    /// is ticked for it.
    /// </summary>
    public DomainResult<ProductionShipment> Ship(ProductionItemId itemId, int quantity, DateOnly shippedOn, string? comment,
        string actorName, DateTimeOffset now)
    {
        if (FindItem(itemId) is not { } item) return ProductionOrderErrors.ItemNotInOrder();
        if (quantity is <= 0 or > ProductionItem.MaxQuantity) return ProductionOrderErrors.QuantityOutOfRange();
        if (quantity > RemainingToShip(itemId)) return ProductionOrderErrors.TooMuchShipped();
        var text = OrderText.Check(comment, ProductionShipment.CommentMaxLength, "comment");
        if (text.IsFailure) return text.Error!;
        var from = _newChanges.Count;
        var shipment = new ProductionShipment(item.Id, quantity, shippedOn, comment, actorName, now);
        _shipments.Add(shipment);
        _newChanges.Add(new ProductionOrderChange(item.Id, item.ModelName, "Відвантаження", null,
            $"{quantity} шт., {Format(shippedOn)}{(shipment.Comment is null ? "" : $", {shipment.Comment}")}",
            actorName, now));
        if (RemainingToShip(itemId) == 0 && !item.Stages.Contains(ProductionStage.Shipped))
            Stages(itemId, [.. item.Stages, ProductionStage.Shipped], actorName, now);
        Publish(ProductionOrderActivity.Shipped, from);
        Touch(now);
        return shipment;
    }

    /// <summary>
    /// «Вказати кількість» of an old «Фактично відвантажено» (PRD-D78): the old «Цех» kept only the stage, so the
    /// shipment gets its real pieces in place; the stage stays ticked and nothing is shipped again.
    /// </summary>
    public DomainResult<ProductionShipment> ConfirmShippedQuantity(ProductionItemId itemId, int quantity,
        DateOnly shippedOn, string? comment, string actorName, DateTimeOffset now)
    {
        if (FindItem(itemId) is not { } item) return ProductionOrderErrors.ItemNotInOrder();
        if (!IsShipmentUnconfirmed(itemId)) return ProductionOrderErrors.ShipmentAlreadyConfirmed();
        if (quantity is <= 0 or > ProductionItem.MaxQuantity) return ProductionOrderErrors.QuantityOutOfRange();
        if (quantity > item.Quantity) return ProductionOrderErrors.TooMuchShipped();
        var text = OrderText.Check(comment, ProductionShipment.CommentMaxLength, "comment");
        if (text.IsFailure) return text.Error!;
        var from = _newChanges.Count;
        var shipment = new ProductionShipment(item.Id, quantity, shippedOn, comment, actorName, now);
        _shipments.Add(shipment);
        _newChanges.Add(new ProductionOrderChange(item.Id, item.ModelName, "Кількість відвантаження",
            "не підтверджена", $"{quantity} шт., {Format(shippedOn)}", actorName, now));
        Publish(ProductionOrderActivity.Shipped, from);
        Touch(now);
        return shipment;
    }

    public DomainResult CancelShipment(int shipmentId, string actorName, DateTimeOffset now)
    {
        var shipment = _shipments.FirstOrDefault(x => x.Id == shipmentId);
        if (shipment is null) return ProductionOrderErrors.ShipmentNotFound();
        _shipments.Remove(shipment);
        var item = Item(shipment.ItemId);
        _newChanges.Add(new ProductionOrderChange(item.Id, item.ModelName, "Відвантаження скасовано",
            $"{shipment.Quantity} шт., {Format(shipment.ShippedOn)}", null, actorName, now));
        Publish(ProductionOrderActivity.ShipmentCancelled, _newChanges.Count - 1);
        Touch(now);
        return DomainResult.Success();
    }

    /// <summary>«Закрити»: everything is shipped.</summary>
    public DomainResult Close(string actorName, DateTimeOffset now)
    {
        if (Status != ProductionOrderStatus.New) return ProductionOrderErrors.NotNew();
        if (!IsFullyShipped) return ProductionOrderErrors.NotFullyShipped();
        ChangeStatus(ProductionOrderStatus.Closed, null, actorName, now);
        Publish(ProductionOrderActivity.Closed, _newChanges.Count - 1);
        return DomainResult.Success();
    }

    /// <summary>«Скасувати» with a reason.</summary>
    public DomainResult Cancel(string reason, string actorName, DateTimeOffset now)
    {
        if (Status != ProductionOrderStatus.New) return ProductionOrderErrors.NotNew();
        var text = OrderText.Check(reason, CancelReasonMaxLength, "reason", required: true);
        if (text.IsFailure) return text;
        ChangeStatus(ProductionOrderStatus.Cancelled, OrderText.Required(reason, CancelReasonMaxLength), actorName, now);
        Publish(ProductionOrderActivity.Cancelled, _newChanges.Count - 1);
        return DomainResult.Success();
    }

    /// <summary>«Повернути в роботу» (Admin): a closed or cancelled order becomes «Нове» again.</summary>
    public DomainResult Reopen(string actorName, DateTimeOffset now)
    {
        if (Status == ProductionOrderStatus.New) return ProductionOrderErrors.AlreadyOpen();
        ChangeStatus(ProductionOrderStatus.New, null, actorName, now);
        Publish(ProductionOrderActivity.Reopened, _newChanges.Count - 1);
        return DomainResult.Success();
    }

    /// <summary>The files of the order; only the commands that add or remove a file load them.</summary>
    public IReadOnlyList<ProductionOrderFile> Files => _files;

    /// <summary>A file may belong to the whole order (no item) or to one of its own items.</summary>
    public DomainResult CanAddFile(ProductionItemId? itemId) =>
        itemId is { } id && FindItem(id) is null ? ProductionOrderErrors.ItemNotInOrder() : DomainResult.Success();

    /// <summary>«Додати файл»: the file joins the order or one of its items with a history line.</summary>
    public DomainResult<ProductionOrderFile> AddFile(ProductionItemId? itemId, ProductionFileKind kind, string name,
        string contentType, long bytes, string url, string? storageKey, string actorName, DateTimeOffset now)
    {
        var added = AddMovedFile(itemId, kind, name, contentType, bytes, url, storageKey, actorName, now);
        if (added.IsSuccess) RecordAbout(itemId, "Файл додано", null, added.Value.Name, actorName, now);
        return added;
    }

    /// <summary>A file moved from the old «Цех»: it keeps who added it there and when, with no history line.</summary>
    public DomainResult<ProductionOrderFile> AddMovedFile(ProductionItemId? itemId, ProductionFileKind kind, string name,
        string contentType, long bytes, string url, string? storageKey, string createdByName, DateTimeOffset createdAt)
    {
        var allowed = CanAddFile(itemId);
        if (allowed.IsFailure) return allowed.Error!;
        var file = new ProductionOrderFile(Id, itemId, kind, name, contentType, bytes, url, storageKey, createdByName,
            createdAt);
        _files.Add(file);
        return file;
    }

    /// <summary>«Видалити файл»: the file is marked deleted (its CDN copy is removed after the save).</summary>
    public DomainResult<ProductionOrderFile> RemoveFile(int fileId, string actorName, DateTimeOffset now)
    {
        var file = _files.FirstOrDefault(x => x.Id == fileId && x.DeletedAt == null);
        if (file is null) return ProductionOrderErrors.FileNotFound();
        file.Delete(now);
        RecordAbout(file.ItemId, "Файл видалено", file.Name, null, actorName, now);
        return file;
    }

    /// <summary>
    /// A history line about an item (or the whole order when <paramref name="itemId"/> is null), such as a file; a
    /// person's line also goes to «Журнал дій».
    /// </summary>
    public void RecordAbout(ProductionItemId? itemId, string field, string? before, string? after, string actorName,
        DateTimeOffset now)
    {
        _newChanges.Add(new ProductionOrderChange(itemId,
            itemId is null ? null : _items.FirstOrDefault(x => x.Id == itemId)?.ModelName, field, before, after,
            actorName, now));
        Publish(ProductionOrderActivity.Noted, _newChanges.Count - 1);
    }

    /// <summary>A history line only, such as «Створено» or «Перенесено»; «Журнал дій» already has the action.</summary>
    public void Record(string field, string? after, string actorName, DateTimeOffset now) =>
        _newChanges.Add(new ProductionOrderChange(null, null, field, null, after, actorName, now));

    private void Publish(ProductionOrderActivity kind, int from) =>
        Raise(new ProductionOrderRecorded(this, kind, _newChanges.Skip(from).ToList()));

    private ProductionItem? FindItem(ProductionItemId itemId) => _items.FirstOrDefault(x => x.Id == itemId);

    private ProductionItem Item(ProductionItemId itemId) =>
        FindItem(itemId) ?? throw new ArgumentException("No such item.", nameof(itemId));

    private static DomainResult CheckHeader(OrderHeader header) => DomainResult.Combine(
        OrderText.Check(header.ClientName, ClientMaxLength, "clientName", required: true),
        OrderText.Check(header.Comment, CommentMaxLength, "comment"));

    private void ChangeStatus(ProductionOrderStatus status, string? reason, string actorName, DateTimeOffset now)
    {
        var before = StatusLabel(Status);
        Status = status;
        CancelReason = reason;
        _newChanges.Add(new ProductionOrderChange(null, null, "Статус", before,
            reason is null ? StatusLabel(status) : $"{StatusLabel(status)}: {reason}", actorName, now));
        Touch(now);
    }

    private static string StatusLabel(ProductionOrderStatus status) => status switch
    {
        ProductionOrderStatus.Closed => "Закрите",
        ProductionOrderStatus.Cancelled => "Скасоване",
        _ => "Нове"
    };

    private void Touch(DateTimeOffset now)
    {
        UpdatedAt = now;
        Version++;
    }

    private void ApplyHeader(OrderHeader header)
    {
        ClientName = OrderText.Required(header.ClientName, ClientMaxLength);
        OrderDate = header.OrderDate;
        Comment = OrderText.Optional(header.Comment, CommentMaxLength);
    }

    private void Track(ProductionItemId? itemId, string? itemName, string field, string? before, string? after, string actorName,
        DateTimeOffset now)
    {
        if (string.Equals(before ?? string.Empty, after ?? string.Empty, StringComparison.Ordinal)) return;
        _newChanges.Add(new ProductionOrderChange(itemId, itemName, field, before, after, actorName, now));
    }

    private static IEnumerable<string> Clean(IEnumerable<string> colors) =>
        colors.Select(x => x.Trim()).Where(x => x.Length > 0);

    private static string Join(IEnumerable<string> values) => string.Join(", ", values);

    private static string Format(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    private static string? Money(decimal? value) => value?.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Describe(IEnumerable<ItemApplication> applications) => string.Join("; ", applications.Select(x =>
        string.Join(", ", new[]
        {
            x.Kind == ItemApplicationKind.Embroidery ? "Вишивка" : "Друк",
            x.EmbroideryNumber, x.Place?.Trim(), x.Description?.Trim(), x.Color?.Trim()
        }.Where(part => !string.IsNullOrEmpty(part)))));
}

/// <summary>Where the order came from: the КП, a copy, or the old app; set once.</summary>
public sealed record OrderOrigin(
    QuoteId? QuoteId,
    string? QuoteNumber,
    CustomerId? CustomerId,
    UserId? ManagerUserId,
    string ManagerName,
    RequestKey? Request,
    string? LegacyId = null,
    ProductionOrderId? CopiedFromOrderId = null);

/// <summary>The fields above the items.</summary>
public sealed record OrderHeader(string ClientName, DateOnly OrderDate, string? Comment);

/// <param name="ChangesSewingRate">Only Admin and the head of the workshop may change the rate.</param>
public sealed record ItemUpdate(ItemDetails Details, decimal? PlannedFabricMeters, bool ChangesSewingRate,
    decimal? SewingRate);
