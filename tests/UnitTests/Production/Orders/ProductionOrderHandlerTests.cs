using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.EntityFrameworkCore;
using Ardalis.Result;
using Production.Application.Abstractions;
using Production.Domain.FabricNorms;
using Production.Application.Features.Orders.Commands.CopyProductionOrder;
using Production.Application.Features.Orders.Commands.CreateProductionOrder;
using Production.Application.Features.Orders.Commands.DeleteProductionOrder;
using Production.Application.Features.Orders.Commands.ImportProductionOrders;
using Production.Application.Features.Orders.Commands.UpdateProductionOrder;
using Production.Application.Features.Orders.Queries.GetProductionQuoteDraft.Results;
using Production.Application.Features.Orders.Queries.GetProductionEmbroideries;
using Production.Application.Features.Orders.Queries.GetProductionOrder;
using Production.Application.Features.Orders.Queries.GetProductionOrderHistory;
using Production.Application.Features.Orders.Queries.GetProductionOrders;
using Production.Application.Features.Orders.Queries.GetProductionQuoteDraft;
using Production.Application.Features.Orders.Queries.GetQuotesWithOrders;
using Production.Application.Features.Orders.Shared;
using Production.Application.Features.Orders.Shared.Access;
using Production.Application.Features.Orders.Shared.Validation;
using Production.Application.Abstractions.Sales;
using Production.Application.Features.Orders.Commands.ImportProductionOrders.Rows;
using Production.Application.Features.Orders.Queries.GetProductionOrders.Results;
using Production.Application.Features.Orders.Shared.Items;
using Production.Application.Features.Orders.Shared.Responses;

namespace UnitTests.Production.Orders;

/// <summary>«Виробничі завдання» from КП (PRD-002).</summary>
public sealed class ProductionOrderHandlerTests
{
    private static readonly ProductionActor Admin = new(1, true, false, false);
    private static readonly ProductionActor Manager = new(2, false, true, false);
    private static readonly ProductionActor OtherManager = new(3, false, true, false);
    private static readonly ProductionActor Chief = new(4, false, false, true);

    [Test]
    public async Task Order_from_a_sent_quote_copies_model_fabric_rate_price_and_plans_fabric()
    {
        using var workshop = Workshop();

        var result = await Create(workshop, Manager, Input());

        Assert.That(result.IsSuccess, Is.True, string.Join("; ", result.Errors));
        var order = await workshop.Db.Orders.Include(x => x.Items).SingleAsync();
        var item = order.Items.Single();
        Assert.Multiple(() =>
        {
            Assert.That(order.Number, Is.EqualTo(1));
            Assert.That(order.QuoteNumber, Is.EqualTo("12-11-2026"));
            Assert.That(order.ManagerName, Is.EqualTo("Анастасія"));
            Assert.That(item.ModelCode, Is.EqualTo("MOD-052"));
            Assert.That(item.FabricCode, Is.EqualTo("FAB-023"));
            Assert.That(item.SewingRate, Is.EqualTo(343.25m));
            Assert.That(item.ReportUnitPrice, Is.EqualTo(1500m), "wholesale price of the variant");
            Assert.That(item.PlannedFabricMeters, Is.EqualTo(7.5m), "two colours: 2.2 + 0.3 per item, 3 items");
            Assert.That(result.Value.Items[0].SewingRate, Is.Null, "a manager never sees the rate");
            Assert.That(result.Value.Items[0].ReportUnitPrice, Is.Null, "only Admin sees КП prices");
        });
    }

    [Test]
    public async Task An_order_needs_an_active_client_card()
    {
        using var workshop = Workshop();

        var result = await Create(workshop, Manager, Input() with { CustomerPublicId = Guid.NewGuid() });

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(result.ValidationErrors.Single().ErrorMessage, Does.Contain("Оберіть клієнта"));
            Assert.That(workshop.Db.Orders.Count(), Is.Zero);
            Assert.That(workshop.QuoteLinker.Links, Is.Empty);
        });
        Assert.That(new CreateProductionOrderValidator().Validate(new CreateProductionOrderCommand(Manager,
            Input() with { CustomerPublicId = Guid.Empty })).Errors.Single().ErrorMessage, Does.Contain("Оберіть клієнта"));
    }

    [Test]
    public async Task A_quote_typed_by_hand_is_linked_to_the_chosen_card_and_the_order_takes_its_name()
    {
        using var workshop = Workshop();
        var agro = Guid.NewGuid();
        workshop.Customers.Active[agro] = new ProductionCustomer(42, agro, "ТОВ «Агро»");
        workshop.Quotes.Quotes[0] = workshop.Quotes.Quotes[0] with { ClientName = "агро вручну", CustomerId = null, CustomerPublicId = null };

        var result = await Create(workshop, Manager, Input() with { CustomerPublicId = agro });

        Assert.That(result.IsSuccess, Is.True, string.Join("; ", result.Errors));
        var order = await workshop.Db.Orders.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That((order.ClientName, order.CustomerId?.Value), Is.EqualTo(("ТОВ «Агро»", (long?)42)));
            Assert.That(workshop.QuoteLinker.Links, Is.EqualTo(new[] { (10L, agro) }));
        });
    }

    [Test]
    public async Task The_quote_of_the_same_card_and_name_is_left_as_it_is()
    {
        using var workshop = Workshop();

        var result = await Create(workshop, Manager, Input());

        Assert.That(result.IsSuccess, Is.True, string.Join("; ", result.Errors));
        Assert.That(workshop.QuoteLinker.Links, Is.Empty);
    }

    [Test]
    public async Task No_order_is_saved_when_the_quote_cannot_be_linked()
    {
        using var workshop = Workshop();
        var agro = Guid.NewGuid();
        workshop.Customers.Active[agro] = new ProductionCustomer(42, agro, "ТОВ «Агро»");
        workshop.QuoteLinker.Refusal = Result.Conflict("КП змінили в іншому вікні. Оновіть сторінку.");

        var result = await Create(workshop, Manager, Input() with { CustomerPublicId = agro });

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        Assert.That(workshop.Db.Orders.Count(), Is.Zero);
    }

    [Test]
    public async Task Each_item_keeps_the_season_of_its_model_and_an_empty_one_stays_empty()
    {
        using var workshop = Workshop();
        workshop.Models.Models.Add(new ProductionModel("MOD-052", "Куртка «Віол»", true, 5, "Зима"));
        workshop.Quotes.Quotes[0] = workshop.Quotes.Quotes[0] with
        {
            Items =
            [
                .. workshop.Quotes.Quotes[0].Items,
                new ProductionQuoteItem(101, 6, "MOD-099", "Костюм «Верде»",
                    [new ProductionQuoteOption(1001, 78, 23, "Грета", 900m, 800m, 700m)])
            ]
        };
        workshop.Models.Models.Add(new ProductionModel("MOD-099", "Костюм «Верде»", true, 6));
        var input = Input() with
        {
            Items = [new CreateProductionItemInput(100, 1000, Details(3)), new CreateProductionItemInput(101, 1001, Details(2))]
        };

        var result = await Create(workshop, Admin, input);

        Assert.That(result.IsSuccess, Is.True, string.Join("; ", result.Errors));
        workshop.Models.Models.Clear();
        var items = (await workshop.Db.Orders.Include(x => x.Items).SingleAsync()).Items.OrderBy(x => x.Position)
            .ToList();
        Assert.Multiple(() =>
        {
            Assert.That(items.Select(x => x.Season), Is.EqualTo(new[] { "Зима", null }));
            Assert.That(items[1].SewingRate, Is.Null, "no rate on the card is not a rate of 0");
        });
    }

    [Test]
    public async Task A_fabric_variant_without_its_own_rate_takes_the_one_rate_of_the_model()
    {
        using var workshop = Workshop();
        workshop.Models.Costs[5] = new(5, "MOD-052", new Dictionary<long, decimal?> { [77] = 0m, [79] = 250m, [80] = 250m });

        var result = await Create(workshop, Admin, Input());

        Assert.That(result.IsSuccess, Is.True, string.Join("; ", result.Errors));
        Assert.That((await workshop.Db.Orders.Include(x => x.Items).SingleAsync()).Items.Single().SewingRate,
            Is.EqualTo(250m));
    }

    [Test]
    public async Task Repeated_press_returns_the_same_order()
    {
        using var workshop = Workshop();
        var input = Input();

        var first = await Create(workshop, Manager, input);
        var second = await Create(workshop, Manager, input);

        Assert.Multiple(() =>
        {
            Assert.That(second.Value.Id, Is.EqualTo(first.Value.Id));
            Assert.That(workshop.Db.Orders.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Manager_cannot_use_another_managers_quote_and_the_workshop_cannot_create()
    {
        using var workshop = Workshop();

        var other = await Create(workshop, OtherManager, Input());
        var chief = await Create(workshop, Chief, Input());

        Assert.Multiple(() =>
        {
            Assert.That(other.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(chief.Status, Is.EqualTo(ResultStatus.Forbidden));
        });
    }

    [Test]
    public async Task Introduction_quote_is_not_passed_to_the_workshop()
    {
        using var workshop = Workshop();
        workshop.Quotes.Quotes[0] = workshop.Quotes.Quotes[0] with { ForWorkshop = false };

        var result = await Create(workshop, Manager, Input());

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
    }

    [Test]
    public async Task Draft_shows_rates_to_admin_but_not_to_a_manager()
    {
        using var workshop = Workshop();
        var handler = new GetProductionQuoteDraftHandler(workshop.Quotes, workshop.Resolver(),
            workshop.Embroideries, workshop.Models, workshop.Customers);

        var admin = await handler.Handle(new(Admin, 10), CancellationToken.None);
        var manager = await handler.Handle(new(Manager, 10), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(admin.Value.Items.Single().Options.Single().SewingRate, Is.EqualTo(343.25m));
            Assert.That(manager.Value.Items.Single().Options.Single().SewingRate, Is.Null);
            Assert.That(manager.Value.Items.Single().Norm!.TwoColorsMain, Is.EqualTo(2.2m));
            Assert.That(manager.Value.Customer, Is.EqualTo(new ProductionQuoteDraftCustomer(Geofizyka, "Геофізика")),
                "the card of the КП is picked in the form (таблиця п.63)");
        });
    }

    [Test]
    public async Task Draft_of_a_quote_typed_by_hand_has_no_card_to_pick()
    {
        using var workshop = Workshop();
        workshop.Quotes.Quotes[0] = workshop.Quotes.Quotes[0] with { CustomerId = null, CustomerPublicId = null };

        var draft = await new GetProductionQuoteDraftHandler(workshop.Quotes, workshop.Resolver(),
            workshop.Embroideries, workshop.Models, workshop.Customers).Handle(new(Manager, 10), CancellationToken.None);

        Assert.That((draft.Value.Customer, draft.Value.ClientName), Is.EqualTo(((ProductionQuoteDraftCustomer?)null, "Геофізика")));
    }

    [Test]
    public async Task Draft_lists_the_extra_fabrics_of_the_model_in_metres_for_the_fabric_variant()
    {
        using var workshop = Workshop();
        workshop.Models.Compositions.Add(new(5, "MOD-052",
        [
            new("Accessory", null, "FAB-040", "Підкладка поліестерова", 1.9m, "Metre", null),
            new("Accessory", null, "FAB-077", "Синтепон 150", 3.5m, "Metre", null, ArticleId: 99),
            new("Accessory", null, "FAB-078", "Утеплювач для іншого варіанта", 2m, "Metre", null, ArticleId: 88),
            new("Accessory", null, "FUR-001", "Нитки", 0.1m, "Piece", null),
            new("Accessory", null, "FAB-050", "Фліс", 0m, "Metre", null),
        ]));
        workshop.Quotes.Quotes[0] = workshop.Quotes.Quotes[0] with
        {
            Items = [new ProductionQuoteItem(100, 5, "MOD-052", "Куртка «Віол»",
                [new ProductionQuoteOption(1000, 99, 23, "Грета", 1800m, 1500m, 1300m)])]
        };

        var draft = await new GetProductionQuoteDraftHandler(workshop.Quotes, workshop.Resolver(),
            workshop.Embroideries, workshop.Models, workshop.Customers).Handle(new(Manager, 10), CancellationToken.None);

        Assert.That(draft.Value.Items.Single().Options.Single().Layers.Select(x => (x.Purpose, x.Code, x.PerItem)),
            Is.EqualTo(new[] { ("Підкладка", (string?)"FAB-040", 1.9m), ("Утеплювач", "FAB-077", 3.5m) }));
    }

    [Test]
    public async Task Update_records_every_changed_field_and_replans_fabric()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;
        var item = created.Items.Single();
        var details = Details(5) with { AdditionalColors = [], SizesText = "M-3, L-2" };

        var updated = await new UpdateProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Cards(),
            workshop.EmbroideryLinks(), workshop.Colors(), workshop.Time)
            .Handle(new(Chief, created.Id, new UpdateProductionOrderInput(created.Version, created.ClientName,
                created.OrderDate, null, [new(item.Id, details, 300m)])), CancellationToken.None);
        var history = (await new GetProductionOrderHistoryHandler(workshop.Db)
            .Handle(new(created.Id), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(updated.IsSuccess, Is.True, string.Join("; ", updated.Errors));
            Assert.That(updated.Value.Items[0].PlannedFabricMeters, Is.EqualTo(12.5m), "one colour: 2.5 per item");
            Assert.That(updated.Value.Items[0].SewingRate, Is.EqualTo(300m), "the head of the workshop sets the rate");
            Assert.That(history.Select(x => x.Field), Is.SupersetOf(new[]
                { "Кількість", "Додаткові кольори", "Розміри", "Розцінка пошиття", "Плановий розхід тканини, м", "Створено" }));
            Assert.That(history.First(x => x.Field == "Плановий розхід тканини, м").After, Is.EqualTo("12.50"));
            Assert.That(history.First(x => x.Field == "Кількість").Before, Is.EqualTo("3"));
            Assert.That(history.First(x => x.Field == "Кількість").ActorName, Is.EqualTo("Начальник"));
        });
    }

    [Test]
    public async Task Stale_save_and_other_managers_edit_are_refused()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;
        var lines = created.Items.Select(x => new UpdateProductionItemInput(x.Id, Details(4), null)).ToArray();
        var handler = new UpdateProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Cards(),
            workshop.EmbroideryLinks(), workshop.Colors(), workshop.Time);

        var other = await handler.Handle(new(OtherManager, created.Id,
            new(created.Version, "Інший", created.OrderDate, null, lines)), CancellationToken.None);
        var stale = await handler.Handle(new(Manager, created.Id,
            new(created.Version + 1, "Інший", created.OrderDate, null, lines)), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(other.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(stale.Status, Is.EqualTo(ResultStatus.Conflict));
        });
    }

    [Test]
    public async Task Manager_cannot_change_the_rate()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;
        var item = created.Items.Single();

        await new UpdateProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Cards(),
            workshop.EmbroideryLinks(), workshop.Colors(), workshop.Time)
            .Handle(new(Manager, created.Id, new(created.Version, created.ClientName, created.OrderDate, null,
                [new(item.Id, Details(3), 1m)])), CancellationToken.None);

        Assert.That((await workshop.Db.Orders.Include(x => x.Items).SingleAsync()).Items.Single().SewingRate,
            Is.EqualTo(343.25m));
    }

    [Test]
    public async Task Copy_is_a_new_order_of_the_person_who_copies()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;

        var copy = await new CopyProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Cards(), workshop.Time)
            .Handle(new(Admin, created.Id, new(Guid.NewGuid())), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(copy.Value.Number, Is.EqualTo(2));
            Assert.That(copy.Value.ManagerName, Is.EqualTo("Власниця"));
            Assert.That(copy.Value.CopiedFromOrderId, Is.EqualTo(created.Id));
            Assert.That(copy.Value.Items.Single().ReportUnitPrice, Is.EqualTo(1500m));
        });
    }

    [Test]
    public async Task A_quote_with_an_order_that_is_not_deleted_is_kept_from_deletion()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;
        var query = new GetQuotesWithOrdersHandler(workshop.Db);

        var before = (await query.Handle(new([10, 11]), CancellationToken.None)).Value;
        await new DeleteProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Time)
            .Handle(new(Admin, created.Id, created.Version), CancellationToken.None);
        var after = (await query.Handle(new([10]), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(before, Is.EqualTo(new long[] { 10 }));
            Assert.That(after, Is.Empty);
        });
    }

    [Test]
    public async Task Only_admin_deletes_and_a_deleted_order_leaves_the_list()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;
        var handler = new DeleteProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Time);

        var manager = await handler.Handle(new(Manager, created.Id, created.Version), CancellationToken.None);
        var admin = await handler.Handle(new(Admin, created.Id, created.Version), CancellationToken.None);
        var list = (await new GetProductionOrdersHandler(workshop.Db, workshop.Models, workshop.Customers, workshop.Time)
            .Handle(new(null, null, null, null), CancellationToken.None)).Value;
        var detail = await new GetProductionOrderHandler(workshop.Cards())
            .Handle(new(Admin, created.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(manager.Status, Is.EqualTo(ResultStatus.Forbidden));
            Assert.That(admin.IsSuccess, Is.True);
            Assert.That(list.Total, Is.Zero);
            Assert.That(detail.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    [Test]
    public async Task Client_card_lists_only_orders_made_from_that_clients_quotes()
    {
        using var workshop = Workshop();
        var created = (await Create(workshop, Manager, Input())).Value;
        await Import(workshop, false, Row("a", 1, "New", "Геофізика"));
        var handler = new GetProductionOrdersHandler(workshop.Db, workshop.Models, workshop.Customers, workshop.Time);

        var clientCard = Guid.Parse("2f0d8f2a-6a0e-4a43-9c71-5d6b1b0e2a09");
        var otherCard = Guid.Parse("71a0c2c9-4a1b-4f5e-8e6a-0b7c5f9d1e33");
        workshop.Customers.Ids[clientCard] = 9;
        workshop.Customers.Ids[otherCard] = 8;

        var client = (await handler.Handle(new(null, null, null, null, CustomerId: 9), CancellationToken.None)).Value;
        var other = (await handler.Handle(new(null, null, null, null, CustomerId: 8), CancellationToken.None)).Value;
        var byCard = (await handler.Handle(new(null, null, null, null, CustomerPublicId: clientCard),
            CancellationToken.None)).Value;
        var byOtherCard = (await handler.Handle(new(null, null, null, null, CustomerPublicId: otherCard),
            CancellationToken.None)).Value;
        var unknownCard = (await handler.Handle(new(null, null, null, null, CustomerPublicId: Guid.NewGuid()),
            CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(client.Items.Select(x => x.Id), Is.EqualTo(new[] { created.Id }));
            Assert.That(other.Total, Is.Zero);
            Assert.That(byCard.Items.Select(x => x.Id), Is.EqualTo(new[] { created.Id }), "the card passes the public id");
            Assert.That(byOtherCard.Total, Is.Zero);
            Assert.That(unknownCard.Total, Is.Zero, "an unknown client lists nothing, not everything");
        });
    }

    [Test]
    public async Task Client_card_lists_orders_moved_from_the_old_workshop_by_quote_number_or_name()
    {
        using var workshop = Workshop();
        await Import(workshop, false, Row("a", 4, "New", "ТОВ «Інший»"), Row("b", 5, "New", " Папір-Мал ТОВ "),
            Row("c", 6, "New", "Геофізика"));
        var handler = new GetProductionOrdersHandler(workshop.Db, workshop.Models, workshop.Customers, workshop.Time);
        var byNumber = Guid.NewGuid();
        var byName = Guid.NewGuid();
        workshop.Customers.Legacy[byNumber] = ([], ["27-10-2026"]);
        workshop.Customers.Legacy[byName] = (["Папір-Мал ТОВ"], ["1-1-2026"]);

        var numberCard = (await handler.Handle(new(null, null, null, null, CustomerPublicId: byNumber),
            CancellationToken.None)).Value;
        var nameCard = (await handler.Handle(new(null, null, null, null, CustomerPublicId: byName),
            CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(numberCard.Total, Is.EqualTo(3), "every moved order of the КП «27-10-2026»");
            Assert.That(nameCard.Items.Select(x => x.Number), Is.EqualTo(new[] { 5 }), "the name, trimmed");
        });
    }

    [Test]
    public async Task List_filters_by_status_search_and_due_date_and_counts_statuses()
    {
        using var workshop = Workshop();
        await Import(workshop, false, Row("a", 1, "Closed", "Геофізика"), Row("b", 2, "New", "School 5"));
        var handler = new GetProductionOrdersHandler(workshop.Db, workshop.Models, workshop.Customers, workshop.Time);

        var newOnly = (await handler.Handle(new(null, "New", null, null), CancellationToken.None)).Value;
        var search = (await handler.Handle(new("school", null, null, null), CancellationToken.None)).Value;
        var due = (await handler.Handle(new(null, null, null, new DateOnly(2026, 11, 1)), CancellationToken.None)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(newOnly.Items.Select(x => x.Number), Is.EqualTo(new[] { 2 }));
            Assert.That(newOnly.Counts, Is.EqualTo(new ProductionOrderCounts(2, 1, 1, 0)));
            Assert.That(search.Items.Single().ClientName, Is.EqualTo("School 5"), "SQLite lowers only Latin; PostgreSQL lowers Cyrillic too");
            Assert.That(due.Total, Is.Zero);
            Assert.That(newOnly.Managers, Is.EqualTo(new[] { "Анастасія" }));
        });
    }

    [Test]
    public async Task Search_needs_every_word_in_the_order_or_its_items_in_any_case()
    {
        using var workshop = Workshop();
        await Import(workshop, false, Row("a", 1, "New", "Геофізика"), Row("b", 2, "New", "School 5"));
        var handler = new GetProductionOrdersHandler(workshop.Db, workshop.Models, workshop.Customers, workshop.Time);

        async Task<int[]> Find(string text) =>
            [.. (await handler.Handle(new(text, null, null, null), CancellationToken.None)).Value.Items.Select(x => x.Number)];

        Assert.Multiple(async () =>
        {
            Assert.That(await Find("геофізика віол"), Is.EqualTo(new[] { 1 }), "client and item model, Cyrillic lowered");
            Assert.That(await Find("school віол"), Is.EqualTo(new[] { 2 }));
            Assert.That(await Find("school геофізика"), Is.Empty, "every word must match");
            Assert.That(await Find("mod-052"), Has.Length.EqualTo(2), "item code");
            Assert.That(await Find("№2"), Is.EqualTo(new[] { 2 }), "order number");
            Assert.That(await Find("100%"), Is.Empty, "a wildcard is a plain character");
        });
    }

    [Test]
    public async Task Import_preview_saves_nothing_and_a_repeat_keeps_moved_orders()
    {
        using var workshop = Workshop();

        var preview = await Import(workshop, true, Row("a", 1, "Closed", "Геофізика"));
        var applied = await Import(workshop, false, Row("a", 1, "Closed", "Геофізика"));
        var repeat = await Import(workshop, false, Row("a", 1, "Closed", "Геофізика"));
        var order = await workshop.Db.Orders.Include(x => x.Items).SingleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(preview.Value.DryRun, Is.True);
            Assert.That(applied.Value.Created, Is.EqualTo(1));
            Assert.That(repeat.Value.Unchanged, Is.EqualTo(1));
            Assert.That(order.ManagerUserId, Is.EqualTo(new UserId(2)), "manager found by email");
            Assert.That(order.Items.Single().PlannedFabricMeters, Is.EqualTo(7.5m));
        });
    }

    [Test]
    public async Task Import_with_a_taken_number_saves_nothing()
    {
        using var workshop = Workshop();
        await Create(workshop, Manager, Input());

        var result = await Import(workshop, false, Row("a", 1, "New", "Геофізика"), Row("b", 2, "New", "Інший"));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Errors, Is.EqualTo(1));
            Assert.That(result.Value.DryRun, Is.True);
            Assert.That(workshop.Db.Orders.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Embroidery_links_a_saved_calculation_and_the_card_shows_it_as_it_is_now()
    {
        using var workshop = Workshop();
        workshop.Embroideries.Calculations[42] = Calculation(42);
        var input = Input() with
        {
            Items = [new CreateProductionItemInput(100, 1000, Details(3) with
            {
                Applications = [new ItemApplicationInput("Embroidery", "Спина", "Логотип", "Помаранчевий", 42)]
            })]
        };

        var created = await Create(workshop, Manager, input);
        workshop.Embroideries.Calculations.Remove(42);
        var after = await new GetProductionOrderHandler(workshop.Cards())
            .Handle(new(Manager, created.Value.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(created.IsSuccess, Is.True, string.Join("; ", created.Errors));
            var application = created.Value.Items.Single().Applications.Single();
            Assert.That(application.EmbroideryNumber, Is.EqualTo("ВШ-0042"));
            Assert.That(application.Embroidery!.StabilizerMetres, Is.EqualTo(0.6m));
            Assert.That(application.Embroidery.MockupUrl, Is.EqualTo("https://cdn.test/logo.png"));
            var kept = after.Value.Items.Single().Applications.Single();
            Assert.That(kept.EmbroideryNumber, Is.EqualTo("ВШ-0042"), "the number stays when the calculation is removed");
            Assert.That(kept.Embroidery, Is.Null);
        });
    }

    [Test]
    public async Task Missing_calculation_is_refused_and_a_kept_link_survives_an_edit()
    {
        using var workshop = Workshop();
        var missing = await Create(workshop, Manager, Input() with
        {
            Items = [new CreateProductionItemInput(100, 1000, Details(3) with
            {
                Applications = [new ItemApplicationInput("Embroidery", null, null, null, 7)]
            })]
        });
        workshop.Embroideries.Calculations[42] = Calculation(42);
        var linked = Details(3) with { Applications = [new ItemApplicationInput("Embroidery", null, null, null, 42)] };
        var created = (await Create(workshop, Manager, Input() with
        {
            Items = [new CreateProductionItemInput(100, 1000, linked)]
        })).Value;
        workshop.Embroideries.Calculations.Clear();

        var updated = await new UpdateProductionOrderHandler(workshop.Db, workshop.Staff, workshop.Cards(),
                workshop.EmbroideryLinks(), workshop.Colors(), workshop.Time)
            .Handle(new(Manager, created.Id, new UpdateProductionOrderInput(created.Version, created.ClientName,
                created.OrderDate, "ок", [new(created.Items[0].Id, linked, null)])), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(missing.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(updated.IsSuccess, Is.True, string.Join("; ", updated.Errors));
            Assert.That(updated.Value.Items[0].Applications[0].EmbroideryNumber, Is.EqualTo("ВШ-0042"));
        });
    }

    [Test]
    public async Task Draft_brings_the_quotes_embroidery_rows_that_still_exist()
    {
        using var workshop = Workshop();
        workshop.Embroideries.Calculations[42] = Calculation(42);
        workshop.Quotes.Quotes[0] = workshop.Quotes.Quotes[0] with
        {
            Embroideries = [new ProductionQuoteEmbroidery(101, 42, "Вишивка логотипу"), new(102, 9, "Видалена")]
        };

        var draft = await new GetProductionQuoteDraftHandler(workshop.Quotes, workshop.Resolver(),
            workshop.Embroideries, workshop.Models, workshop.Customers).Handle(new(Manager, 10), CancellationToken.None);

        Assert.That(draft.Value.Embroideries.Select(x => (x.QuoteItemId, x.Calculation.Number)),
            Is.EqualTo(new[] { (101L, "ВШ-0042") }));
    }

    private static ProductionEmbroideryResponse Calculation(long id) => new(id, $"ВШ-{id:D4}", "Логотип", "Геофізика",
        "Garment", 3, 8000, "20×20", 3, 0.6m, null, "https://cdn.test/logo.png", "https://cdn.test/logo-thumb.webp");

    internal static ProductionTestHarness Workshop()
    {
        var workshop = new ProductionTestHarness();
        workshop.Staff.Staff.AddRange([
            new(1, "Власниця", "owner@brevi.ua"), new(2, "Анастасія", "anastasia@brevi.ua"),
            new(3, "Інший менеджер", null), new(4, "Начальник", null)
        ]);
        workshop.Fabrics.Fabrics.Add(new(23, "FAB-023", "Тканина «Грета»"));
        workshop.Models.Costs[5] = new(5, "MOD-052", new Dictionary<long, decimal?> { [77] = 343.254m });
        workshop.Db.FabricNorms.Add(ModelFabricNorm.Create("MOD-052",
            new FabricNormValues(2.5m, 2.2m, 0.3m, null, null, null), new UserId(1), workshop.Time.GetUtcNow()).Value);
        workshop.Db.SaveChanges();
        workshop.Quotes.Quotes.Add(new ProductionQuote(10, "12-11-2026", true, "Геофізика", 9, 2, "Анастасія",
        [
            new ProductionQuoteItem(100, 5, "MOD-052", "Куртка «Віол»",
                [new ProductionQuoteOption(1000, 77, 23, "Грета", 1800m, 1500m, 1300m)])
        ], CustomerPublicId: Geofizyka));
        workshop.Customers.Active[Geofizyka] = new ProductionCustomer(9, Geofizyka, "Геофізика");
        return workshop;
    }

    internal static ProductionItemDetailsInput Details(int quantity) => new(quantity, new DateOnly(2026, 11, 19),
        "Темно-сірий", ["Червоний"], null, "Світловідбивна стрічка", null,
        [new ItemApplicationInput("Embroidery", "Спина", "Логотип", "Помаранчевий")]);

    /// <summary>The client card of the КП in <see cref="Workshop"/>.</summary>
    internal static readonly Guid Geofizyka = Guid.Parse("5b1f0c3e-7a2d-4c11-9f0e-2d3c4b5a6f70");

    internal static CreateProductionOrderInput Input() => new(Guid.NewGuid(), 10, Geofizyka,
        new DateOnly(2026, 11, 4), null, "Wholesale", [new CreateProductionItemInput(100, 1000, Details(3))]);

    internal static Task<Result<ProductionOrderResponse>> Create(ProductionTestHarness workshop, ProductionActor actor,
        CreateProductionOrderInput input) =>
        new CreateProductionOrderHandler(workshop.Db, workshop.Quotes, workshop.Staff, workshop.Resolver(),
            workshop.Cards(), workshop.EmbroideryLinks(), workshop.Colors(), workshop.Time,
            new OrderCustomers(workshop.Customers, workshop.QuoteLinker)).Handle(new(actor, input), CancellationToken.None).AsTask();

    private static ProductionOrderImportRow Row(string id, int number, string status, string client) => new(id, number,
        "27-10-2026", client, "anastasia@brevi.ua", "Анастасія", status, new DateOnly(2026, 10, 9), null,
        [new ProductionItemImportRow("MOD-052", "Куртка «Віол»", "FAB-023", "Грета", 343.25m, Details(3))]);

    private static Task<Result<ProductionOrderImportResult>> Import(ProductionTestHarness workshop, bool dryRun,
        params ProductionOrderImportRow[] rows) =>
        new ImportProductionOrdersHandler(workshop.Db, workshop.Staff, workshop.Time, new BuildingBlocks.Infrastructure.DomainEvents.DomainEventSuppression())
            .Handle(new(Admin, rows, dryRun), CancellationToken.None).AsTask();
}
