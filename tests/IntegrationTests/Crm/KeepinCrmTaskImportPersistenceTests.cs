using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using BuildingBlocks.Infrastructure.KeepinCrm;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Counterparties.Contracts.Customers;
using Crm.Domain.Leads;
using Crm.Domain.Leads.Identifiers;
using Crm.Domain.Leads.ValueObjects;
using Crm.Domain.Tasks;
using Crm.Domain.Tasks.ValueObjects;
using Crm.Infrastructure.Adapters.Counterparties;
using Crm.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IntegrationTests.Crm;

/// <summary>
/// «Оновити з KeepinCRM» of manager tasks over the real crm schema (TSK-002): the new column and its unique index, the
/// client and lead links, the advisory lock and an idempotent repeat.
/// </summary>
[NonParallelizable]
public sealed class KeepinCrmTaskImportPersistenceTests : CrmDatabaseFixture
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private readonly Guid _client = Guid.NewGuid();

    [Test]
    public async Task Tasks_are_imported_once_and_linked_to_clients_and_leads()
    {
        LeadId lead;
        await using (var seed = Context())
        {
            var created = Lead.CreateFromKeepin(new LeadKeepinCard(200, "ТОВ Лід", null, null, null, null, null),
                DateOnly.FromDateTime(Now.UtcDateTime), Now).Value;
            seed.Leads.Add(created);
            await seed.SaveChangesAsync();
            lead = created.Id;
        }

        var source = new Source([Task(1, 100), Task(2, 200), Task(3, 300), Task(4, null, Now.AddDays(-200))]);
        var first = await ImportAsync(source);
        var second = await ImportAsync(source);

        await using var db = Context();
        var tasks = await db.ManagerTasks.AsNoTracking().OrderBy(x => x.KeepinCrmTaskId).ToListAsync();
        Assert.Multiple(() =>
        {
            var r = first.Value;
            Assert.That((r.Received, r.Added, r.Updated, r.Unchanged, r.ChangedInBrevi, r.OldCompletedSkipped,
                r.AssigneeNotFound, r.LinkedToCustomer, r.LinkedToLead), Is.EqualTo((4, 3, 0, 0, 0, 1, 0, 1, 1)));
            Assert.That(first.Value.Skipped, Is.Empty);
            Assert.That((second.Value.Added, second.Value.Unchanged), Is.EqualTo((0, 3)));
            Assert.That(tasks.Select(x => x.KeepinCrmTaskId!.Value.Value), Is.EqualTo(new long[] { 1, 2, 3 }));
            Assert.That((tasks[0].CustomerPublicId, tasks[0].CustomerName), Is.EqualTo(((Guid?)_client, "ТОВ Вектум")));
            Assert.That(tasks[1].LeadId, Is.EqualTo((LeadId?)lead));
            Assert.That((tasks[2].CustomerPublicId, tasks[2].LeadId), Is.EqualTo(((Guid?)null, (LeadId?)null)));
            Assert.That(tasks.All(x => x.KeepinCrmSyncedVersion == x.Version), Is.True);
        });
    }

    [Test]
    public async Task The_same_KeepinCRM_task_cannot_be_saved_twice()
    {
        await ImportAsync(new Source([Task(1, null)]));
        await using var db = Context();
        var copy = ManagerTask.ImportFromKeepinCrm(
            KeepinCrmTaskMapper.Map(Task(1, null), Person, Person, null, Now), Now).Value;
        db.ManagerTasks.Add(copy);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        Assert.That((error!.InnerException as PostgresException)?.SqlState, Is.EqualTo(PostgresErrorCodes.UniqueViolation));
    }

    [Test]
    public async Task Only_one_KeepinCRM_run_holds_the_shared_lock()
    {
        var first = await new KeepinCrmReadLock(Connection).TryAcquireAsync(CancellationToken.None);
        var second = await new KeepinCrmReadLock(Connection).TryAcquireAsync(CancellationToken.None);
        Assert.Multiple(() =>
        {
            Assert.That(first, Is.Not.Null);
            Assert.That(second, Is.Null);
        });

        await first!.DisposeAsync();
        var again = await new KeepinCrmReadLock(Connection).TryAcquireAsync(CancellationToken.None);
        Assert.That(again, Is.Not.Null);
        await again!.DisposeAsync();
    }

    private static readonly ManagerTaskPerson Person = new(new UserId(1), "Директор");

    private async Task<Result<ImportTasksFromKeepinCrmResponse>> ImportAsync(IKeepinCrmTaskSource source)
    {
        await using var db = Context();
        return await new ImportTasksFromKeepinCrmHandler(new KeepinCrmReadLock(Connection), source,
            new KeepinCrmTaskCustomerLinks(new Directory(_client)), new KeepinCrmTaskLeadLinks(db), new Staff(), db,
            new FixedClock()).Handle(new ImportTasksFromKeepinCrmCommand(1), CancellationToken.None);
    }

    private static KeepinCrmTask Task(long id, long? clientId, DateTimeOffset? completed = null) =>
        new(id, $"Завдання {id}", "Коментар", false, Now.AddDays(1), completed, Now.AddDays(-1), clientId, null,
            new KeepinCrmPerson("Ольга Коваль", null), null);

    private sealed class Source(IReadOnlyList<KeepinCrmTask> tasks) : IKeepinCrmTaskSource
    {
        public Task<KeepinCrmTasksResult> GetAllAsync(CancellationToken cancellationToken) =>
            System.Threading.Tasks.Task.FromResult(KeepinCrmTasksResult.Success(tasks));
    }

    private sealed class Directory(Guid client) : ICustomerDirectory
    {
        public Task<CustomerPage> SearchAsync(string? search, IReadOnlyCollection<Guid>? ids, bool activeOnly, int page,
            int pageSize, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<CustomerInfo>> FindByKeepinIdsAsync(IReadOnlyCollection<string> keepinIds,
            CancellationToken cancellationToken) =>
            System.Threading.Tasks.Task.FromResult<IReadOnlyList<CustomerInfo>>(keepinIds.Contains("100")
                ? [new CustomerInfo(client, "ТОВ Вектум", null, true, "100")]
                : []);

        public Task<long?> FindInternalIdAsync(Guid publicId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<string>?> FindPhoneNumbersAsync(Guid publicId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<CustomerRef?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyDictionary<string, CustomerRef>> FindActiveByKeepinIdsAsync(
            IReadOnlyCollection<string> keepinIds, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyDictionary<string, CustomerRef>> FindActiveByNamesAsync(IReadOnlyCollection<string> names,
            CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CustomerLinkKeys?> FindLinkKeysAsync(Guid publicId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class Staff : ITaskStaffReader
    {
        private static readonly TaskStaffMember Olha = new(17, "Ольга Коваль", null);

        public Task<IReadOnlyList<TaskStaffMember>> ListAssigneesAsync(CancellationToken cancellationToken) =>
            System.Threading.Tasks.Task.FromResult<IReadOnlyList<TaskStaffMember>>([Olha]);

        public Task<TaskStaffMember?> FindAssigneeAsync(int userId, CancellationToken cancellationToken) =>
            System.Threading.Tasks.Task.FromResult<TaskStaffMember?>(userId == 17 ? Olha : null);

        public Task<TaskStaffMember?> FindAsync(int userId, CancellationToken cancellationToken) =>
            System.Threading.Tasks.Task.FromResult<TaskStaffMember?>(userId == 1 ? new TaskStaffMember(1, "Директор", null) : null);
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
