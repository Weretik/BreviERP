using Ardalis.Result;
using ActivityLog.Contracts.Actors;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Application.Features.Customers.Commands.DeleteCustomerFile;
using Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;
using Counterparties.Domain.Customers;
using Microsoft.Extensions.Logging.Abstractions;

namespace UnitTests.Counterparties.Customers.Files;

/// <summary>Upload and delete of a client file: CDN first, row second, no orphan either way (CP-003 SC-01, SC-03, SC-06).</summary>
[TestFixture]
public sealed class CustomerFileHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);
    private static readonly CustomerActor OtherManager = new(9, IsAdmin: false);

    private sealed class Storage : ICustomerFileStorage
    {
        public List<string> Uploaded { get; } = [];
        public List<string> Deleted { get; } = [];

        public Task UploadAsync(Stream content, string storageKey, string contentType, CancellationToken cancellationToken)
        {
            Uploaded.Add(storageKey);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
        {
            Deleted.Add(storageKey);
            return Task.CompletedTask;
        }

        public Task<byte[]> DownloadAsync(string storageKey, CancellationToken cancellationToken) => Task.FromResult(Array.Empty<byte>());

        public string? PublicUrl(string storageKey) => "https://cdn.example" + storageKey;
    }

    /// <summary>An in-memory store: one client, saving may be made to fail.</summary>
    private sealed class Store(Customer? customer) : ICustomerFileStore
    {
        public bool FailSave { get; init; }

        public Task<bool> ExistsAsync(Guid customerPublicId, CancellationToken cancellationToken) =>
            Task.FromResult(customer?.PublicId == customerPublicId);

        public Task<Result<T>> ChangeAsync<T>(Guid customerPublicId, Func<Customer, Result<T>> change,
            CancellationToken cancellationToken)
        {
            if (customer?.PublicId != customerPublicId) return Task.FromResult<Result<T>>(Result.NotFound());
            var result = change(customer);
            if (result.IsSuccess && FailSave) throw new InvalidOperationException("database is down");
            return Task.FromResult(result);
        }
    }

    private sealed class Names : IActivityActorNames
    {
        public Task<string?> FindAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(userId == 9 ? "Анна Менеджер" : null);
    }

    private static Customer NewCustomer() =>
        Customer.Create("organization", "ТОВ «Агро»", null, null, new UserId(1)).Value;

    private static UploadCustomerFileHandler Upload(Store store, Storage storage) =>
        new(store, storage, new Names(), new FakeClock(Now));

    private static UploadCustomerFileCommand Command(Guid customerId, string fileName = @"C:\docs\договір.PDF") =>
        new(customerId, OtherManager, new MemoryStream([1, 2, 3]), fileName, "application/pdf", 3);

    [Test]
    public async Task A_manager_uploads_a_file_to_any_client_and_sees_it_with_their_name()
    {
        var customer = NewCustomer();
        var storage = new Storage();

        var result = await Upload(new Store(customer), storage).Handle(Command(customer.PublicId), default);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That((result.Value.Name, result.Value.Bytes, result.Value.UploadedByName, result.Value.UploadedAt),
                Is.EqualTo(("договір.PDF", 3L, "Анна Менеджер", Now)));
            Assert.That(storage.Uploaded.Single(), Does.StartWith($"/counterparties/customers/{customer.PublicId:N}/").And.EndWith(".pdf"));
            Assert.That(customer.ActiveFiles.Single().StorageKey, Is.EqualTo(storage.Uploaded.Single()));
            Assert.That(storage.Deleted, Is.Empty);
        });
    }

    [Test]
    public async Task An_unknown_client_is_not_found_and_nothing_is_uploaded()
    {
        var storage = new Storage();

        var result = await Upload(new Store(null), storage).Handle(Command(Guid.NewGuid()), default);

        Assert.That((result.Status, storage.Uploaded.Count), Is.EqualTo((ResultStatus.NotFound, 0)));
    }

    [Test]
    public async Task A_refused_file_is_removed_from_the_cdn()
    {
        var customer = NewCustomer();
        for (var i = 0; i < Customer.MaxFiles; i++)
            customer.AddFile(OtherManager.Author, $"{i}.pdf", "application/pdf", 1, $"/k/{i}.pdf", Now);
        var storage = new Storage();

        var result = await Upload(new Store(customer), storage).Handle(Command(customer.PublicId), default);

        Assert.That((result.IsSuccess, storage.Deleted), Is.EqualTo((false, storage.Uploaded)));
    }

    [Test]
    public async Task A_failed_save_removes_the_uploaded_file_from_the_cdn()
    {
        var customer = NewCustomer();
        var storage = new Storage();

        await Assert.ThatAsync(async () =>
            await Upload(new Store(customer) { FailSave = true }, storage).Handle(Command(customer.PublicId), default),
            Throws.InvalidOperationException);
        Assert.That(storage.Deleted, Is.EqualTo(storage.Uploaded));
    }

    [Test]
    public async Task Deleting_hides_the_file_and_removes_it_from_the_cdn()
    {
        var customer = NewCustomer();
        var file = customer.AddFile(OtherManager.Author, "a.pdf", "application/pdf", 1, "/k/a.pdf", Now).Value;
        var storage = new Storage();
        var handler = new DeleteCustomerFileHandler(new Store(customer), storage, new FakeClock(Now),
            NullLogger<DeleteCustomerFileHandler>.Instance);

        var result = await handler.Handle(new DeleteCustomerFileCommand(customer.PublicId, file.PublicId, OtherManager), default);
        var again = await handler.Handle(new DeleteCustomerFileCommand(customer.PublicId, file.PublicId, OtherManager), default);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(customer.ActiveFiles, Is.Empty);
            Assert.That(storage.Deleted, Is.EqualTo(new[] { "/k/a.pdf" }));
            Assert.That(again.Status, Is.EqualTo(ResultStatus.NotFound));
        });
    }

    private sealed class FakeClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
