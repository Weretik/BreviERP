using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.ReferenceData;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Features.Suppliers.Commands.DeleteSupplier;
using Counterparties.Contracts.Suppliers;
using Counterparties.Domain.Suppliers;
using Moq;

namespace UnitTests.Counterparties.Suppliers;

/// <summary>CP-001 R-04: no foreign key crosses schemas, so a supplier that fabrics or accessories name is not deleted.</summary>
public sealed class DeleteSupplierTests
{
    private static (DeleteSupplierHandler Handler, Mock<ISupplierRepository> Repository) Create(bool used)
    {
        var repository = new Mock<ISupplierRepository>();
        repository.Setup(x => x.FirstOrDefaultAsync(It.IsAny<SupplierByIdSpec>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Supplier.Create(new SupplierId(5), "Спецтекстиль, ТОВ").Value);
        var usage = new Mock<ISupplierUsageSource>();
        usage.Setup(x => x.IsUsedAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(used);
        return (new DeleteSupplierHandler(repository.Object, [usage.Object]), repository);
    }

    [Test]
    public async Task A_supplier_in_use_is_kept_with_a_conflict()
    {
        var (handler, repository) = Create(used: true);

        var result = await handler.Handle(new DeleteSupplierCommand(5), CancellationToken.None);

        Assert.That(result.Status, Is.EqualTo(ResultStatus.Conflict));
        repository.Verify(x => x.DeleteAsync(It.IsAny<Supplier>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task A_supplier_nobody_uses_is_deleted()
    {
        var (handler, repository) = Create(used: false);

        var result = await handler.Handle(new DeleteSupplierCommand(5), CancellationToken.None);

        Assert.That(result.IsSuccess, Is.True);
        repository.Verify(x => x.DeleteAsync(It.IsAny<Supplier>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}
