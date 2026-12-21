using Counterparties.Application.Abstractions.Customers.Staff;
using Ardalis.Result;
using BuildingBlocks.Application.KeepinCrm;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Abstractions.Suppliers;
using Counterparties.Application.Abstractions.Suppliers.KeepinCrm;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Suppliers.Commands.SyncKeepinCrmSuppliers;
using Counterparties.Domain.Suppliers;
using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UnitTests.Platform.KeepinCrm;

namespace UnitTests.Counterparties.KeepinCrm;

/// <summary>
/// The client and supplier syncs share one KeepinCRM read lock with the deal, task and lead imports: while another run
/// holds it they answer 409 without calling KeepinCRM, and they release it after their own run.
/// </summary>
public sealed class KeepinCrmCounterpartySyncLockTests
{
    private Mock<IKeepinCrmClientSource> _clients = null!;
    private Mock<IKeepinCrmSupplierSource> _suppliers = null!;

    [SetUp]
    public void SetUp()
    {
        _clients = new Mock<IKeepinCrmClientSource>();
        _suppliers = new Mock<IKeepinCrmSupplierSource>();
    }

    private SyncKeepinCrmClientsHandler Clients(IKeepinCrmReadLock readLock) =>
        new(new KeepinCrmClientSync(_clients.Object, Mock.Of<ICustomerKeepinSyncStore>(),
            new KeepinCrmClientSyncSettings(new UserId(1)),
            Mock.Of<ICustomerStaffLookup>(), TimeProvider.System,
            new BuildingBlocks.Infrastructure.DomainEvents.DomainEventSuppression(),
            NullLogger<KeepinCrmClientSync>.Instance), readLock);

    private SyncKeepinCrmSuppliersHandler Suppliers(IKeepinCrmReadLock readLock) =>
        new(new KeepinCrmSupplierSync(new BuildingBlocks.Infrastructure.DomainEvents.DomainEventSuppression(),
            _suppliers.Object, Mock.Of<ISupplierRepository>(), TimeProvider.System,
            NullLogger<KeepinCrmSupplierSync>.Instance), readLock);

    [Test]
    public async Task Both_syncs_are_refused_while_another_KeepinCRM_run_holds_the_lock()
    {
        var held = new FakeKeepinCrmReadLock { HeldElsewhere = true };

        var clients = await Clients(held).Handle(new SyncKeepinCrmClientsCommand(false, false), CancellationToken.None);
        var suppliers = await Suppliers(held).Handle(new SyncKeepinCrmSuppliersCommand(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((clients.Status, suppliers.Status), Is.EqualTo((ResultStatus.Conflict, ResultStatus.Conflict)));
            Assert.That(clients.Errors.Concat(suppliers.Errors), Has.All.EqualTo(KeepinCrmReadRun.AlreadyRunning));
            _clients.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
            _suppliers.Verify(x => x.GetAllAsync(It.IsAny<CancellationToken>()), Times.Never);
        });
    }

    [Test]
    public async Task A_sync_releases_the_lock_even_when_KeepinCRM_cannot_be_read()
    {
        var free = new FakeKeepinCrmReadLock();
        _clients.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new KeepinCrmClientsUnavailableException("KeepinCRM недоступний. Дані в Brevi не змінено."));
        _suppliers.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<KeepinCrmSupplierSnapshot>());

        var clients = await Clients(free).Handle(new SyncKeepinCrmClientsCommand(false, false), CancellationToken.None);
        var suppliers = await Suppliers(free).Handle(new SyncKeepinCrmSuppliersCommand(), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That((clients.Status, suppliers.Status),
                Is.EqualTo((ResultStatus.Unavailable, ResultStatus.Unavailable)));
            Assert.That((free.Acquired, free.Released), Is.EqualTo((2, 2)));
        });
    }
}
