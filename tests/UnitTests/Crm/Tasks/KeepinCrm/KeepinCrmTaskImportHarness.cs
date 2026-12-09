using Ardalis.Result;
using BuildingBlocks.Infrastructure.Database;
using Crm.Application.Abstractions.Tasks;
using Crm.Application.Abstractions.Tasks.KeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm;
using Crm.Application.Features.Tasks.Commands.ImportTasksFromKeepinCrm.Source;
using Crm.Domain.Tasks;
using Crm.Infrastructure.Persistence.Configurations.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using UnitTests.TestSupport;

namespace UnitTests.Crm.Tasks.KeepinCrm;

/// <summary>The manager task tables on in-memory SQLite with the real mapping.</summary>
internal sealed class TaskImportTestDb(DbContextOptions<TaskImportTestDb> options) : DbContext(options), ITaskStore
{
    public DbSet<ManagerTask> ManagerTasks => Set<ManagerTask>();
    public IQueryable<ManagerTaskEvent> ManagerTaskEvents => Set<ManagerTaskEvent>().AsNoTracking();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.AddTypedIds(typeof(ManagerTask).Assembly);

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfiguration(new ManagerTaskConfiguration());
        builder.ApplyConfiguration(new ManagerTaskStepConfiguration());
        builder.ApplyConfiguration(new ManagerTaskEventConfiguration());
    }
}

internal sealed class FakeTaskSource : IKeepinCrmTaskSource
{
    public KeepinCrmTasksResult Answer { get; set; } = KeepinCrmTasksResult.Success([]);
    public int Calls { get; private set; }

    public Task<KeepinCrmTasksResult> GetAllAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(Answer);
    }
}

internal sealed class FakeTaskLinks : IKeepinCrmTaskLinks
{
    public Dictionary<long, KeepinCrmTaskLink> Links { get; } = [];
    public List<IReadOnlyCollection<long>> Calls { get; } = [];

    public Task<IReadOnlyDictionary<long, KeepinCrmTaskLink>> FindAsync(IReadOnlyCollection<long> keepinClientIds,
        CancellationToken cancellationToken)
    {
        Calls.Add(keepinClientIds);
        return Task.FromResult<IReadOnlyDictionary<long, KeepinCrmTaskLink>>(
            keepinClientIds.Where(Links.ContainsKey).ToDictionary(x => x, x => Links[x]));
    }
}

internal sealed class FakeTaskStaff : ITaskStaffReader
{
    public List<TaskStaffMember> Managers { get; } =
    [
        new(17, "Олена Коваль", "olena@brevi.test"),
        new(18, "Ігор Петренко", "igor@brevi.test"),
    ];

    public int ListCalls { get; private set; }

    public Task<IReadOnlyList<TaskStaffMember>> ListAssigneesAsync(CancellationToken cancellationToken)
    {
        ListCalls++;
        return Task.FromResult<IReadOnlyList<TaskStaffMember>>(Managers);
    }

    public Task<TaskStaffMember?> FindAssigneeAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Managers.FirstOrDefault(x => x.UserId == userId));

    public Task<TaskStaffMember?> FindAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(userId == 1 ? new TaskStaffMember(1, "Директор", "boss@brevi.test")
            : Managers.FirstOrDefault(x => x.UserId == userId));
}

internal sealed class FakeTaskImportLock : IKeepinCrmTaskImportLock
{
    public bool HeldElsewhere { get; set; }
    public int Released { get; private set; }

    public Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IAsyncDisposable?>(HeldElsewhere ? null : new Held(this));

    private sealed class Held(FakeTaskImportLock owner) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            owner.Released++;
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>The KeepinCRM task import with a fake clock, KeepinCRM, client links, staff and lock (TSK-002).</summary>
internal sealed class KeepinCrmTaskImportHarness : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;

    public KeepinCrmTaskImportHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _connection.WithSearch();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakeTaskSource Source { get; } = new();
    public FakeTaskLinks Links { get; } = new();
    public FakeTaskStaff Staff { get; } = new();
    public FakeTaskImportLock Lock { get; } = new();

    public TaskImportTestDb NewContext() =>
        new(new DbContextOptionsBuilder<TaskImportTestDb>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    public void KeepinCrmReturns(params KeepinCrmTask[] tasks) => Source.Answer = KeepinCrmTasksResult.Success(tasks);

    /// <summary>One import pressed by <paramref name="userId"/> in its own unit of work, as each request has.</summary>
    public async Task<Result<ImportTasksFromKeepinCrmResponse>> ImportAsync(int userId = 1)
    {
        await using var db = NewContext();
        return await new ImportTasksFromKeepinCrmHandler(Lock, Source, Links, Staff, db, Time)
            .Handle(new ImportTasksFromKeepinCrmCommand(userId), CancellationToken.None);
    }

    public static KeepinCrmTask Task(long id, string? title = "Зателефонувати клієнту", long? clientId = null,
        DateTimeOffset? completed = null, KeepinCrmPerson? responsible = null, KeepinCrmPerson? creator = null,
        string? deal = null, bool important = false) =>
        new(id, title, "Уточнити дату доставки", important, Now.AddDays(1), completed, Now.AddDays(-1), clientId, deal,
            responsible ?? new KeepinCrmPerson("Олена Коваль", "OLENA@brevi.test "), creator);

    public void Dispose() => _connection.Dispose();
}
