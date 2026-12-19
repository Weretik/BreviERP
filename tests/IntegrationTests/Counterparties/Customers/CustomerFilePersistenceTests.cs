using ActivityLog.Contracts.Actors;
using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Counterparties.Application.Abstractions.Customers;
using Counterparties.Application.Abstractions.Customers.Files;
using Counterparties.Application.Features.Customers.Commands.DeleteCustomerFile;
using Counterparties.Application.Features.Customers.Commands.UploadCustomerFile;
using Counterparties.Application.Features.Customers.Queries.GetCustomerFileContent;
using Counterparties.Application.Features.Customers.Queries.GetCustomerFiles;
using Counterparties.Domain.Customers;
using Counterparties.Domain.Customers.History;
using Counterparties.Infrastructure.Persistence.Repositories.CustomerFiles;
using Counterparties.Infrastructure.Persistence.Repositories.Customers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace IntegrationTests.Counterparties.Customers;

/// <summary>Files of a client card in PostgreSQL: upload, list, open, delete, history and merge (CP-003 SC-01–SC-05).</summary>
[NonParallelizable]
public sealed class CustomerFilePersistenceTests : CounterpartiesDatabaseFixture
{
    private static readonly CustomerActor OtherManager = new(9, IsAdmin: false);

    private sealed class Names : IActivityActorNames
    {
        public Task<string?> FindAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(userId == 9 ? "Анна Менеджер" : null);
    }

    private sealed class Storage : ICustomerFileStorage
    {
        public Dictionary<string, byte[]> Objects { get; } = [];

        public async Task UploadAsync(Stream content, string storageKey, string contentType, CancellationToken cancellationToken)
        {
            using var copy = new MemoryStream();
            await content.CopyToAsync(copy, cancellationToken);
            Objects[storageKey] = copy.ToArray();
        }

        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
        {
            Objects.Remove(storageKey);
            return Task.CompletedTask;
        }

        public Task<byte[]> DownloadAsync(string storageKey, CancellationToken cancellationToken) =>
            Task.FromResult(Objects[storageKey]);

        public string? PublicUrl(string storageKey) => "https://cdn.example" + storageKey;
    }

    private async Task<Guid> SeedCustomerAsync(string name = "ТОВ «Агро»")
    {
        await using var db = Context();
        var customer = Customer.Create("organization", name, null, null, new UserId(1)).Value;
        db.Customers.Add(customer);
        await db.SaveChangesAsync();
        return customer.PublicId;
    }

    private async Task<Result<CustomerFileView>> UploadAsync(Guid customerId, Storage storage, string name = "договір.pdf")
    {
        await using var db = Context();
        return await new UploadCustomerFileHandler(new CustomerFileStore(db), storage, new Names(), TimeProvider.System)
            .Handle(new UploadCustomerFileCommand(customerId, OtherManager, new MemoryStream([1, 2, 3]), name,
                "application/pdf", 3), default);
    }

    [Test]
    public async Task A_manager_uploads_lists_opens_and_deletes_a_file_of_another_managers_client()
    {
        var customerId = await SeedCustomerAsync();
        var storage = new Storage();

        var uploaded = await UploadAsync(customerId, storage);
        Assert.That(uploaded.IsSuccess, Is.True);

        await using (var read = Context())
        {
            var list = await new GetCustomerFilesHandler(new CustomerReadRepository(read), new CustomerFileReadRepository(read), new Names())
                .Handle(new GetCustomerFilesQuery(customerId), default);
            var content = await new GetCustomerFileContentHandler(new CustomerReadRepository(read), new CustomerFileReadRepository(read), storage)
                .Handle(new GetCustomerFileContentQuery(customerId, uploaded.Value.PublicId), default);
            var foreign = await new GetCustomerFileContentHandler(new CustomerReadRepository(read), new CustomerFileReadRepository(read), storage)
                .Handle(new GetCustomerFileContentQuery(await SeedCustomerAsync("ТОВ «Інший»"), uploaded.Value.PublicId), default);
            Assert.Multiple(() =>
            {
                Assert.That(list.Value.Select(x => (x.Name, x.Bytes, x.UploadedByName)),
                    Is.EqualTo(new[] { ("договір.pdf", 3L, "Анна Менеджер") }));
                Assert.That((content.Value.Content, content.Value.Inline), Is.EqualTo((new byte[] { 1, 2, 3 }, true)));
                Assert.That(foreign.Status, Is.EqualTo(ResultStatus.NotFound));
            });
        }

        await using (var write = Context())
        {
            var deleted = await new DeleteCustomerFileHandler(new CustomerFileStore(write), storage, TimeProvider.System,
                NullLogger<DeleteCustomerFileHandler>.Instance).Handle(
                new DeleteCustomerFileCommand(customerId, uploaded.Value.PublicId, OtherManager), default);
            Assert.That(deleted.IsSuccess, Is.True);
        }

        await using var check = Context();
        var rows = await check.Set<global::Counterparties.Domain.Customers.Files.CustomerFile>().AsNoTracking().ToListAsync();
        var actions = await check.Set<CustomerChange>().AsNoTracking().OrderBy(x => x.Id).Select(x => x.Action).ToListAsync();
        var after = await new GetCustomerFilesHandler(new CustomerReadRepository(check), new CustomerFileReadRepository(check), new Names())
            .Handle(new GetCustomerFilesQuery(customerId), default);
        Assert.Multiple(() =>
        {
            Assert.That(rows.Single().DeletedBy, Is.EqualTo((UserId?)new UserId(9)));
            Assert.That(after.Value, Is.Empty);
            Assert.That(storage.Objects, Is.Empty);
            Assert.That(actions, Does.Contain(CustomerChangeActions.FileAdded).And.Contain(CustomerChangeActions.FileRemoved));
        });
    }

    [Test]
    public async Task Merging_moves_the_files_to_the_client_that_stays()
    {
        var survivorId = await SeedCustomerAsync();
        var victimId = await SeedCustomerAsync("ТОВ «Агро» дубль");
        var storage = new Storage();
        await UploadAsync(victimId, storage, "прайс.xlsx");

        await using (var db = Context())
        {
            var merged = await new global::Counterparties.Application.Features.Customers.Commands.MergeCustomers.MergeCustomersHandler(
                new CustomerMutationStore(db)).Handle(new global::Counterparties.Application.Features.Customers.Commands.MergeCustomers.MergeCustomersCommand(
                survivorId, victimId, 1, 1, "дубль", Guid.NewGuid(), new CustomerActor(1, IsAdmin: true)), default);
            Assert.That(merged.IsSuccess, Is.True, string.Join(", ", merged.Errors));
        }

        await using var read = Context();
        var files = await new GetCustomerFilesHandler(new CustomerReadRepository(read), new CustomerFileReadRepository(read), new Names())
            .Handle(new GetCustomerFilesQuery(survivorId), default);
        Assert.That(files.Value.Select(x => x.Name), Is.EqualTo(new[] { "прайс.xlsx" }));
    }
}
