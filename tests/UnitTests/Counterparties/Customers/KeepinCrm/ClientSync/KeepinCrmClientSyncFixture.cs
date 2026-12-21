using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Infrastructure.DomainEvents;
using Counterparties.Application.Abstractions.Customers.KeepinCrm;
using Counterparties.Application.Abstractions.Customers.Staff;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Results;
using Counterparties.Application.Features.Customers.Commands.SyncKeepinCrmClients.Source;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.Identifiers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Counterparties.Customers.KeepinCrm.ClientSync;

/// <summary>Clients, an in-memory sync store and a fixed clock for the KeepinCRM client sync tests.</summary>
internal static class KeepinCrmClientSyncFixture
{
    public static readonly UserId Owner = new(1);
    public static readonly DateTimeOffset Now = new(2026, 11, 3, 7, 0, 0, TimeSpan.Zero);

    public static KeepinCrmClientSnapshot Client(string id, string? company, string? person = null,
        string[]? phones = null, bool archived = false) =>
        new(id, company, person, phones ?? [], [], archived);

    public static Customer Linked(long id, string keepinId, string name)
    {
        var customer = Unlinked(id, name);
        customer.AddExternalIdentity(KeepinCrmClientIdentity.Create(keepinId).Value);
        return customer;
    }

    public static Customer Unlinked(long id, string name)
    {
        var customer = Customer.Create("organization", name, null, null, Owner).Value;
        typeof(Customer).GetProperty(nameof(Customer.Id))!.SetValue(customer, new CustomerId(id));
        return customer;
    }

    public static KeepinCrmClientSync Sync(Store store, params KeepinCrmClientSnapshot[] clients)
    {
        var source = new Mock<IKeepinCrmClientSource>();
        source.Setup(x => x.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(clients);
        return new KeepinCrmClientSync(source.Object, store, new KeepinCrmClientSyncSettings(Owner), new StaffLookup(),
            new FixedTime(), new DomainEventSuppression(), NullLogger<KeepinCrmClientSync>.Instance);
    }

    /// <summary>Brevi managers: two people, and a name two accounts share.</summary>
    public static readonly CustomerStaffMember[] Staff =
        [new(17, "Олена Коваль"), new(18, "Анастасія Мельник"), new(21, "Ірина Бондар"), new(22, "Ірина Бондар")];

    public sealed class StaffLookup : ICustomerStaffLookup
    {
        public Task<IReadOnlyList<CustomerStaffMember>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CustomerStaffMember>>(Staff);

        public Task<CustomerStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(Staff.FirstOrDefault(x => x.Id == userId));
    }

    public sealed class Store(List<Customer> customers, params long[] inUse) : ICustomerKeepinSyncStore
    {
        public List<Customer> Added { get; } = [];
        public List<Customer> Removed { get; } = [];
        public int Saves { get; private set; }
        public DateTimeOffset? SyncedAt { get; private set; }

        public Task<IReadOnlyList<Customer>> ListWithDetailsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Customer>>(customers.Concat(Added).ToList());

        public Task<IReadOnlySet<CustomerId>> ListInUseAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<CustomerId>>(inUse.Select(x => new CustomerId(x)).ToHashSet());

        public void Add(Customer customer) => Added.Add(customer);
        public void Remove(Customer customer) => Removed.Add(customer);

        public Task SaveAsync(DateTimeOffset syncedAt, CancellationToken cancellationToken)
        {
            Saves++;
            SyncedAt = syncedAt;
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
