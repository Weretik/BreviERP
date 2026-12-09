using Ardalis.Result;
using Ardalis.Specification;
using BuildingBlocks.Domain.Identifiers.Products;
using Catalog.Application.Abstractions;
using Catalog.Application.Abstractions.Media;
using Catalog.Application.Features.Product.Commands.AttachSewingPassport;
using Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;
using Catalog.Application.Features.Product.Commands.RemoveSewingPassport;
using Catalog.Application.Features.Product.Queries.GetProductMediaUsages;
using Catalog.Application.Features.Product.Queries.GetSewingPassport;
using Catalog.Application.Features.Product.Shared.Passports;
using Catalog.Domain.Products;
using Catalog.Domain.Products.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Moq;

namespace UnitTests.Catalog.Products.Passports;

/// <summary>Attach, remove, read and auto-link of model passports (CAT-020 R-06–R-11).</summary>
public sealed class SewingPassportHandlerTests
{
    [Test]
    public async Task Attach_needs_a_library_pdf_and_a_repeat_changes_nothing()
    {
        var setup = new Setup();
        setup.Model(1, "MOD-001", "246", "247");
        setup.Document(10);
        setup.Photo(20);

        var attached = await setup.Attach(1, 10);
        var repeat = await setup.Attach(1, 10);
        var photo = await setup.Attach(1, 20);
        var missing = await setup.Attach(1, 99);

        Assert.Multiple(() =>
        {
            Assert.That(attached.Value.MediaFileId, Is.EqualTo(10));
            Assert.That(attached.Value.ContentUrl, Is.EqualTo("/api/media/files/10/content"));
            Assert.That(attached.Value.PageCount, Is.EqualTo(3));
            Assert.That(repeat.IsSuccess, Is.True);
            Assert.That(photo.Status, Is.EqualTo(ResultStatus.Invalid));
            Assert.That(missing.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(setup.Products[1].PassportMediaFileId, Is.EqualTo(new MediaFileId(10)));
        });
    }

    [Test]
    public async Task Ppe_product_refuses_a_passport_and_an_unknown_product_is_not_found()
    {
        var setup = new Setup();
        setup.Products[5] = ProductPassportTests.NewProduct(5, ProductType.Ppe);
        setup.Document(10);

        var ppe = await setup.Attach(5, 10);
        var unknown = await setup.Attach(6, 10);

        Assert.Multiple(() =>
        {
            Assert.That(ppe.Status, Is.EqualTo(ResultStatus.Conflict));
            Assert.That(unknown.Status, Is.EqualTo(ResultStatus.NotFound));
            Assert.That(setup.Saves, Is.Zero);
        });
    }

    [Test]
    public async Task Get_and_remove_show_the_passport_or_its_absence()
    {
        var setup = new Setup();
        setup.Model(1, "MOD-001", "246").AttachPassport(new MediaFileId(10), DateTimeOffset.UtcNow);
        setup.Model(2, "MOD-002", "248").AttachPassport(new MediaFileId(11), DateTimeOffset.UtcNow);
        setup.Document(10);

        var present = await setup.Get(1);
        var gone = await setup.Get(2);
        var removed = await new RemoveSewingPassportHandler(setup.Repository.Object, setup.Time)
            .Handle(new RemoveSewingPassportCommand(1), CancellationToken.None);
        var afterRemove = await setup.Get(1);

        Assert.Multiple(() =>
        {
            Assert.That(present.Value.FileName, Is.EqualTo("passport-10.pdf"));
            Assert.That(gone.Value.Missing, Is.True, "the library file was deleted");
            Assert.That(removed.Value.MediaFileId, Is.Null);
            Assert.That(afterRemove.Value.MediaFileId, Is.Null);
        });
    }

    [Test]
    public async Task Auto_link_links_by_article_numbers_and_reports_every_other_file_with_its_reason()
    {
        var setup = new Setup();
        setup.Model(1, "MOD-001", "246", "247");
        setup.Model(2, "MOD-002", "600", "601");
        setup.Model(3, "MOD-003", "969", "970").AttachPassport(new MediaFileId(90), DateTimeOffset.UtcNow);
        setup.Model(4, "MOD-004", "750", "751");
        foreach (var id in new[] { 10, 11, 12, 13, 14, 15, 17 }) setup.Document(id);
        setup.Photo(16);

        var report = (await setup.AutoLink(false,
            (10, "ВЕРДЕ 246-247 — паспорт моделі.pdf"),
            (11, "КУР’ЄР 600-601 — паспорт моделі.pdf"),
            (12, "ПУЛЬС 969–970 — паспорт моделі.pdf"),
            (13, "паспорт без номерів.pdf"),
            (14, "НЕВІДОМА 111-112.pdf"),
            (15, "ЗМІШАНА 246-600.pdf"),
            (16, "ФОТО 750-751.pdf"),
            (17, "ДРУГИЙ ВЕРДЕ 246-247.pdf"),
            (18, "НЕМАЄ 750-751.pdf"))).Value;

        Assert.Multiple(() =>
        {
            Assert.That(report.Files.Select(x => (x.Status, x.Reason)), Is.EqualTo(new (string, string?)[]
            {
                ("linked", null),
                ("linked", null),
                ("notMatched", "modelHasOtherPassport"),
                ("notMatched", "noArticleNumbers"),
                ("notMatched", "articlesNotFound"),
                ("notMatched", "articlesOfDifferentModels"),
                ("notMatched", "notADocument"),
                ("notMatched", "modelHasOtherPassport"),
                ("notMatched", "fileNotFound"),
            }));
            Assert.That(report.Files[0].ModelCode, Is.EqualTo("MOD-001"));
            Assert.That(report.Files[0].ProductId, Is.EqualTo(1));
            Assert.That((report.Linked, report.AlreadyLinked, report.NotMatched), Is.EqualTo((2, 0, 7)));
            Assert.That(setup.Products[1].PassportMediaFileId, Is.EqualTo(new MediaFileId(10)));
            Assert.That(setup.Products[3].PassportMediaFileId, Is.EqualTo(new MediaFileId(90)), "kept without replace");
            Assert.That(setup.Saves, Is.EqualTo(1), "one SaveChanges for the whole request");
        });
    }

    [Test]
    public async Task Auto_link_repeat_changes_nothing_and_replace_takes_over_another_passport()
    {
        var setup = new Setup();
        setup.Model(1, "MOD-001", "246", "247");
        setup.Model(3, "MOD-003", "969", "970").AttachPassport(new MediaFileId(90), DateTimeOffset.UtcNow);
        setup.Document(10);
        setup.Document(12);

        await setup.AutoLink(false, (10, "ВЕРДЕ 246-247.pdf"));
        var repeat = (await setup.AutoLink(false, (10, "ВЕРДЕ 246-247.pdf"))).Value;
        var replaced = (await setup.AutoLink(true, (12, "ПУЛЬС 969–970.pdf"))).Value;

        Assert.Multiple(() =>
        {
            Assert.That(repeat.Files.Single().Status, Is.EqualTo("alreadyLinked"));
            Assert.That(replaced.Files.Single().Status, Is.EqualTo("linked"));
            Assert.That(setup.Products[3].PassportMediaFileId, Is.EqualTo(new MediaFileId(12)));
            Assert.That(setup.Saves, Is.EqualTo(2), "the repeat saved nothing");
        });
    }

    [Test]
    public void Auto_link_takes_one_to_two_hundred_distinct_files()
    {
        var validator = new AutoLinkSewingPassportsValidator();
        PassportFileInput File(int id) => new(id, $"М {id}.pdf");

        Assert.Multiple(() =>
        {
            Assert.That(validator.Validate(new AutoLinkSewingPassportsCommand([], false)).IsValid, Is.False);
            Assert.That(validator.Validate(new AutoLinkSewingPassportsCommand([File(1), File(1)], false)).IsValid, Is.False);
            Assert.That(validator.Validate(new AutoLinkSewingPassportsCommand(
                Enumerable.Range(1, 201).Select(File).ToList(), false)).IsValid, Is.False);
            Assert.That(validator.Validate(new AutoLinkSewingPassportsCommand([new(1, "")], false)).IsValid, Is.False);
            Assert.That(validator.Validate(new AutoLinkSewingPassportsCommand([File(1), File(2)], true)).IsValid, Is.True);
        });
    }

    [Test]
    public async Task Library_learns_that_a_pdf_is_a_passport()
    {
        var setup = new Setup();
        setup.Model(1, "MOD-001", "246").AttachPassport(new MediaFileId(10), DateTimeOffset.UtcNow);
        var usages = setup.Products.Values.ToList();
        var read = new Mock<ICatalogReadRepository<Product>>();
        read.Setup(x => x.ListAsync(It.IsAny<ISpecification<Product>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ISpecification<Product> spec, CancellationToken _) => spec.Evaluate(usages).ToList());

        var result = await new GetProductMediaUsagesHandler(read.Object)
            .Handle(new GetProductMediaUsagesQuery([10]), CancellationToken.None);

        Assert.That(result.Value.Single(), Is.EqualTo(new ProductMediaUsage(10, 1, "Модель 1", IsPassport: true)));
    }

    private sealed class Setup
    {
        private readonly Dictionary<int, ProductMediaFile> _files = [];

        public Setup()
        {
            Repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<ISpecification<Product>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ISpecification<Product> spec, CancellationToken _) => spec.Evaluate(Products.Values).FirstOrDefault());
            Repository.Setup(x => x.ListAsync(It.IsAny<ISpecification<Product>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ISpecification<Product> spec, CancellationToken _) => spec.Evaluate(Products.Values).ToList());
            Repository.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).Callback(() => Saves++).ReturnsAsync(1);
            Reader.Setup(x => x.ListAsync(It.IsAny<ISpecification<Product, SewingModelSkuRow>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ISpecification<Product, SewingModelSkuRow> spec, CancellationToken _) =>
                    spec.Evaluate(Products.Values).ToList());
            Reader.Setup(x => x.FirstOrDefaultAsync(It.IsAny<ISpecification<Product, ProductPassportRow>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((ISpecification<Product, ProductPassportRow> spec, CancellationToken _) =>
                    spec.Evaluate(Products.Values).FirstOrDefault());
            Media.Setup(x => x.GetFilesAsync(It.IsAny<IReadOnlyCollection<int>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((IReadOnlyCollection<int> ids, CancellationToken _) =>
                    ids.Where(_files.ContainsKey).ToDictionary(x => x, x => _files[x]));
        }

        public Dictionary<int, Product> Products { get; } = [];
        public Mock<ICatalogRepository<Product>> Repository { get; } = new();
        public Mock<ICatalogReadRepository<Product>> Reader { get; } = new();
        public Mock<IProductMediaReader> Media { get; } = new();
        public FakeTimeProvider Time { get; } = new(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero));
        public int Saves { get; private set; }

        public Product Model(int id, string code, params string[] skus)
        {
            var product = ProductPassportTests.NewProduct(id);
            product.SetModelCode(code, Time.GetUtcNow()).ThrowIfFailure();
            foreach (var (sku, index) in skus.Select((sku, index) => (sku, index)))
                product.AddArticle(SewingArticle.Create(new ArticleId(id * 100 + index + 1), product.Id, sku).Value,
                    Time.GetUtcNow()).ThrowIfFailure();
            Products[id] = product;
            return product;
        }

        public void Document(int id) => _files[id] = new ProductMediaFile(id, $"passport-{id}.pdf",
            $"https://cdn.test/{id}.pdf", null, true, 3, $"/api/media/files/{id}/content");

        public void Photo(int id) => _files[id] = new ProductMediaFile(id, $"photo-{id}.jpg", $"https://cdn.test/{id}.jpg", null);

        public async Task<Result<SewingPassportResponse>> Attach(int productId, int fileId)
        {
            var command = new AttachSewingPassportCommand(productId, fileId);
            return await new AttachSewingPassportHandler(Repository.Object, Media.Object, Time).Handle(command, CancellationToken.None);
        }

        public async Task<Result<SewingPassportResponse>> Get(int productId) =>
            await new GetSewingPassportHandler(Reader.Object, Media.Object)
                .Handle(new GetSewingPassportQuery(productId), CancellationToken.None);

        public async Task<Result<PassportLinkReport>> AutoLink(bool replace, params (int Id, string Name)[] files) =>
            await new AutoLinkSewingPassportsHandler(Repository.Object, Reader.Object, Media.Object, Time,
                    NullLogger<AutoLinkSewingPassportsHandler>.Instance)
                .Handle(new AutoLinkSewingPassportsCommand(
                    files.Select(x => new PassportFileInput(x.Id, x.Name)).ToList(), replace), CancellationToken.None);
    }
}
