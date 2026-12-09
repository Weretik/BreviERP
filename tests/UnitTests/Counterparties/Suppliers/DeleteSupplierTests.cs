using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;
using Counterparties.Application.Features.Suppliers.Shared;
using Counterparties.Contracts.Suppliers;
using Counterparties.Domain.Suppliers;
using Moq;

namespace UnitTests.Counterparties.Suppliers;

/// <summary>
/// CP-001 R-04: no foreign key crosses schemas, so a supplier that any module names (Reference fabrics and
/// accessories, Catalog PPE, Warehouse movements, Purchasing invoices) is not deleted.
/// </summary>
public sealed class DeleteSupplierTests
{
    private static (DeleteSupplierHandler Handler, Mock<ISupplierRepository> Repository) Create(params bool[] used)
    {
        var repository = new Mock<ISupplierRepository>();
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<SupplierByIdSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Supplier.Create(new SupplierId(5), "Спецтекстиль, ТОВ").Value);
        var sources = used.Select(flag =>
        {
            var usage = new Mock<ISupplierUsageSource>();
            usage.Setup(x => x.IsUsedAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(flag);
            return usage.Object;
        }).ToArray();
        return (new DeleteSupplierHandler(repository.Object, sources), repository);
    }

    [Test]
    public async Task A_supplier_in_use_is_kept_with_a_conflict()
    {
        var (handler, repository) = Create(true);

        var result = await handler.Handle(new DeleteSupplierCommand(5), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        repository.Verify(x => x.DeleteAsync(It.IsAny<Supplier>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestCase(true, false, false, false)]
    [TestCase(false, true, false, false)]
    [TestCase(false, false, true, false)]
    [TestCase(false, false, false, true)]
    public async Task A_supplier_any_module_uses_is_kept(bool reference, bool catalog, bool warehouse, bool purchasing)
    {
        var (handler, repository) = Create(reference, catalog, warehouse, purchasing);

        var result = await handler.Handle(new DeleteSupplierCommand(5), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        repository.Verify(x => x.DeleteAsync(It.IsAny<Supplier>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task A_supplier_nobody_uses_is_deleted_with_one_save()
    {
        var (handler, repository) = Create(false, false, false, false);

        var result = await handler.Handle(new DeleteSupplierCommand(5), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        repository.Verify(x => x.DeleteAsync(It.IsAny<Supplier>(), It.IsAny<CancellationToken>()), Times.Once);
        repository.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task A_missing_supplier_is_not_found()
    {
        var repository = new Mock<ISupplierRepository>();
        var handler = new DeleteSupplierHandler(repository.Object, []);

        var result = await handler.Handle(new DeleteSupplierCommand(5), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ResultStatus.NotFound));
    }
}
