using Production.Application.Abstractions.Materials;
using Production.Application.Features.Orders.Queries.GetProductionOrder;
using Production.Application.Features.Orders.Shared.Access;

namespace UnitTests.Production.Orders.Card;

/// <summary>«Опис» of an item for the order page and the print form «Завдання на виробництво».</summary>
public sealed class ProductionOrderDescriptionTests
{
    private static readonly ProductionActor Manager = new(2, false, true, false);

    [Test]
    public async Task Description_has_category_season_fabric_properties_and_saved_composition()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        workshop.Fabrics.Fabrics.Clear();
        workshop.Fabrics.Fabrics.Add(new ProductionFabric(23, "FAB-023", "Тканина «Грета»", null, "100% бавовна", "450"));
        workshop.Models.Models.Add(new("MOD-052", "Куртка «Віол»", true, 5, "Зима"));
        workshop.Models.Compositions.Add(new(5, "MOD-052",
        [
            new("Accessory", null, "FUR-021", "Підкладка поліестерова", 1.9m, "Metre", null),
            new("Accessory", null, "FUR-023", "Синтепон 150", 3.5m, "Metre", null),
            new("Accessory", null, "FUR-001", "Нитки", 0.1m, "Piece", null),
        ]));
        var created = await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input());

        var card = (await new GetProductionOrderHandler(workshop.Cards())
            .Handle(new(Manager, created.Value.Id), CancellationToken.None)).Value;

        var description = card.Items[0].Description!;
        Assert.Multiple(() =>
        {
            Assert.That((description.Category, description.Season), Is.EqualTo(("Куртка", "Зима")));
            Assert.That((description.FabricComposition, description.FabricDensity), Is.EqualTo(("100% бавовна", "450")));
            Assert.That(description.CompositionConfirmed, Is.True);
            Assert.That(description.Composition.Select(x => (x.Purpose, x.MaterialCode, x.Color, x.NormPerItem, x.Plan)),
                Is.EqualTo(new[]
                {
                    ("Верх", (string?)"FAB-023", (string?)"Темно-сірий", (decimal?)2.2m, (decimal?)6.6m),
                    ("Верх", "FAB-023", "Червоний", 0.3m, 0.9m),
                    ("Підкладка", "FUR-021", null, 1.9m, 5.7m),
                    ("Утеплювач", "FUR-023", null, 3.5m, 10.5m),
                }), "three items; thread is not a layer");
        });
    }

    [Test]
    public async Task Composition_is_not_confirmed_without_a_catalog_composition()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var created = await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input());

        var card = (await new GetProductionOrderHandler(workshop.Cards())
            .Handle(new(Manager, created.Value.Id), CancellationToken.None)).Value;

        var description = card.Items[0].Description!;
        Assert.Multiple(() =>
        {
            Assert.That(description.CompositionConfirmed, Is.False);
            Assert.That(description.Season, Is.Null);
            Assert.That(description.FabricComposition, Is.Null);
            Assert.That(description.Composition.Select(x => x.Purpose), Is.EqualTo(new[] { "Верх", "Верх" }),
                "the fabric rows from the norm are still shown");
        });
    }

    [Test]
    public async Task Item_without_a_norm_shows_one_top_row_with_the_planned_metres()
    {
        using var workshop = ProductionOrderHandlerTests.Workshop();
        var created = await ProductionOrderHandlerTests.Create(workshop, Manager, ProductionOrderHandlerTests.Input());
        workshop.Db.FabricNorms.RemoveRange(workshop.Db.FabricNorms);
        await workshop.Db.SaveChangesAsync();

        var card = (await new GetProductionOrderHandler(workshop.Cards())
            .Handle(new(Manager, created.Value.Id), CancellationToken.None)).Value;

        var row = card.Items[0].Description!.Composition.Single();
        Assert.That((row.Color, row.NormPerItem, row.Plan), Is.EqualTo(("Темно-сірий", (decimal?)null, (decimal?)7.5m)));
    }
}
