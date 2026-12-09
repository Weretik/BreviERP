using BuildingBlocks.Domain.Events;
using BuildingBlocks.Domain.Identifiers.Products;
using Catalog.Application.Features.Activity.EventHandlers;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Enums;
using Catalog.Domain.Products.ValueObjects;

namespace UnitTests.Catalog.Products.Passports;

/// <summary>The passport of a sewing model on the Product aggregate (CAT-020 R-05–R-07, R-12).</summary>
public sealed class ProductPassportTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);

    internal static Product NewProduct(int id = 1, ProductType type = ProductType.Sewing) =>
        Product.Create(new ProductId(id), $"Модель {id}", $"Модель {id}", ProductSlug.Create($"model-{id}").Value, type, Now).Value;

    [Test]
    public void Sewing_model_attaches_replaces_and_removes_its_passport()
    {
        var product = NewProduct();

        var attached = product.AttachPassport(new MediaFileId(10), Now);
        var replaced = product.AttachPassport(new MediaFileId(11), Now);
        var afterReplace = product.PassportMediaFileId;
        var removed = product.RemovePassport(Now);

        Assert.Multiple(() =>
        {
            Assert.That(attached.IsSuccess && replaced.IsSuccess && removed.IsSuccess, Is.True);
            Assert.That(afterReplace, Is.EqualTo(new MediaFileId(11)));
            Assert.That(product.PassportMediaFileId, Is.Null);
        });
    }

    [Test]
    public void Ppe_product_has_no_passport()
    {
        var product = NewProduct(type: ProductType.Ppe);

        var result = product.AttachPassport(new MediaFileId(10), Now);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error!.Code, Is.EqualTo("Catalog.Product.Passport.SewingOnly"));
            Assert.That(product.PassportMediaFileId, Is.Null);
        });
    }

    [Test]
    public void Model_with_a_passport_cannot_become_ppe()
    {
        var product = NewProduct();
        product.AttachPassport(new MediaFileId(10), Now);

        var result = product.Update(product.Name, product.RuName, product.Slug, ProductType.Ppe, Now);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(product.Type, Is.EqualTo(ProductType.Sewing));
        });
    }

    [Test]
    public void Passport_change_is_one_journal_entry_and_a_repeat_records_nothing()
    {
        var product = NewProduct();
        product.AttachPassport(new MediaFileId(10), Now);
        ((IHasDomainEvents)product).ClearDomainEvents();

        product.AttachPassport(new MediaFileId(10), Now);
        product.RemovePassport(Now);
        var removedOnce = ((IHasDomainEvents)product).DomainEvents.ToList();
        ((IHasDomainEvents)product).ClearDomainEvents();
        product.RemovePassport(Now);

        Assert.Multiple(() =>
        {
            Assert.That(new ProductActivity().Describe(removedOnce.Single())!.Summary, Is.EqualTo("Змінено: паспорт"));
            Assert.That(((IHasDomainEvents)product).DomainEvents, Is.Empty);
        });
    }
}
