using BuildingBlocks.Domain.Identifiers.People;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using Shipping.Application.Abstractions.Customers;
using Shipping.Application.Abstractions.NovaPoshta;
using Shipping.Application.Features.Addresses.Shared;
using Shipping.Application.Features.Shipments.Shared;
using Shipping.Domain.Shipments.Tracking;
using Shipping.Infrastructure.Persistence;
using UnitTests.TestSupport;

namespace UnitTests.Shipping.Application;

internal sealed class FakeCustomers : ICustomerLookup
{
    public Dictionary<Guid, ShippingCustomer> Active { get; } = [];
    public Dictionary<Guid, CustomerId> Inactive { get; } = [];
    public Dictionary<Guid, CustomerId[]> MergedInto { get; } = [];
    public List<(CustomerId Customer, ShippingLegalEntity Entity)> LegalEntities { get; } = [];

    public async Task<IReadOnlyList<CustomerId>> FindCardIdsAsync(Guid publicId, CancellationToken cancellationToken) =>
        await FindIdAsync(publicId, cancellationToken) is { } id ? [id, .. MergedInto.GetValueOrDefault(publicId, [])] : [];

    public Task<ShippingLegalEntity?> FindLegalEntityAsync(CustomerId customerId, CustomerLegalEntityId legalEntityId,
        CancellationToken cancellationToken) =>
        Task.FromResult(LegalEntities.Where(x => x.Customer == customerId && x.Entity.Id == legalEntityId)
            .Select(x => x.Entity).SingleOrDefault());

    public Task<CustomerId?> FindIdAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(Active.TryGetValue(publicId, out var x) ? x.Id
            : Inactive.TryGetValue(publicId, out var id) ? id : (CustomerId?)null);

    public Task<ShippingCustomer?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(Active.GetValueOrDefault(publicId));
}

internal sealed class FakeNovaPoshtaSettings : INovaPoshtaSettings
{
    public bool Configured { get; set; } = true;
}

internal sealed class FakeNovaPoshta : INovaPoshtaApi
{
    public Dictionary<string, WaybillStatus> Statuses { get; } = [];
    public string? Failure { get; set; }
    public List<IReadOnlyList<WaybillQuery>> Asked { get; } = [];

    public Task<WaybillStatusesRead> GetStatusesAsync(IReadOnlyList<WaybillQuery> waybills,
        CancellationToken cancellationToken)
    {
        Asked.Add(waybills);
        if (Failure is not null) return Task.FromResult(WaybillStatusesRead.Unavailable(Failure));
        var found = waybills.Where(x => Statuses.ContainsKey(x.Number)).ToDictionary(x => x.Number, x => Statuses[x.Number]);
        return Task.FromResult(new WaybillStatusesRead(found, null));
    }
}

/// <summary>«Відправки» on SQLite in memory with a fake clock, clients and Nova Poshta.</summary>
internal sealed class ShippingTestHarness : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    public static readonly Guid Client = Guid.Parse("0193e000-0000-7000-8000-000000000001");
    public static readonly Guid OtherClient = Guid.Parse("0193e000-0000-7000-8000-000000000002");
    public static readonly Guid ArchivedClient = Guid.Parse("0193e000-0000-7000-8000-000000000003");

    private readonly SqliteConnection _connection;

    public ShippingTestHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
        Customers.Active[Client] = new ShippingCustomer(new CustomerId(10), "Папір-Мал ТОВ");
        Customers.Active[OtherClient] = new ShippingCustomer(new CustomerId(11), "ТД ЦУМ");
        Customers.Inactive[ArchivedClient] = new CustomerId(12);
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakeCustomers Customers { get; } = new();
    public FakeNovaPoshtaSettings Settings { get; } = new();
    public FakeNovaPoshta NovaPoshta { get; } = new();

    public ShippingDbContext NewContext() =>
        new(new DbContextOptionsBuilder<ShippingDbContext>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    public static AddressInput Branch(string city = "Київ", string point = "12", string phone = "067 123-45-67") =>
        new("branch", city, point, "Олена Коваль", phone, null, null);

    public static ShipmentInput Waybill(Guid addressId, string number = "20450123456789", int daysAgo = 0) =>
        new(number, DateOnly.FromDateTime(Now.UtcDateTime).AddDays(-daysAgo), 1, null, addressId);

    public void Dispose() => _connection.Dispose();
}
