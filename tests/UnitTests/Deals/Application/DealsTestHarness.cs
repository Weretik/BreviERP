using Ardalis.Result;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Deals.Infrastructure.Persistence;
using Deals.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using UnitTests.TestSupport;

namespace UnitTests.Deals.Application;

internal sealed class FakeAgreementSource : IKeepinCrmAgreementSource
{
    public KeepinCrmAgreementsResult Answer { get; set; } = KeepinCrmAgreementsResult.Success([]);
    public int Calls { get; private set; }

    public Task<KeepinCrmAgreementsResult> GetAllAsync(CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(Answer);
    }
}

internal sealed class FakeCustomerLookup : IKeepinCrmCustomerLookup
{
    public Dictionary<string, KeepinCrmCustomerMatch> Customers { get; } = new(StringComparer.Ordinal);
    public List<IReadOnlyCollection<string>> Calls { get; } = [];

    public Task<IReadOnlyDictionary<string, KeepinCrmCustomerMatch>> FindAsync(IReadOnlyCollection<string> keepinClientIds,
        CancellationToken cancellationToken)
    {
        Calls.Add(keepinClientIds);
        return Task.FromResult<IReadOnlyDictionary<string, KeepinCrmCustomerMatch>>(
            keepinClientIds.Where(Customers.ContainsKey).ToDictionary(x => x, x => Customers[x]));
    }
}

internal sealed class FakeImportLock : IKeepinCrmImportLock
{
    public bool HeldElsewhere { get; set; }
    public int Released { get; private set; }

    public Task<IAsyncDisposable?> TryAcquireAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IAsyncDisposable?>(HeldElsewhere ? null : new Held(this));

    private sealed class Held(FakeImportLock owner) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            owner.Released++;
            return ValueTask.CompletedTask;
        }
    }
}

/// <summary>«Угоди» on SQLite in memory with a fake clock, a fake KeepinCRM, client lookup and import lock.</summary>
internal sealed class DealsTestHarness : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;

    public DealsTestHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _connection.WithSearch();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakeAgreementSource Source { get; } = new();
    public FakeCustomerLookup Customers { get; } = new();
    public FakeImportLock Lock { get; } = new();

    public DealsDbContext NewContext() =>
        new(new DbContextOptionsBuilder<DealsDbContext>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    public void KeepinCrmReturns(params KeepinCrmAgreement[] agreements) =>
        Source.Answer = KeepinCrmAgreementsResult.Success(agreements);

    /// <summary>One import in its own unit of work, as each request has.</summary>
    public async Task<Result<ImportDealsFromKeepinCrmResponse>> ImportAsync()
    {
        await using var db = NewContext();
        return await new ImportDealsFromKeepinCrmHandler(Lock, Source, Customers, new DealRepository(db), db, Time)
            .Handle(new ImportDealsFromKeepinCrmCommand(), CancellationToken.None);
    }

    public static KeepinCrmAgreement Agreement(long id, string? title = "Угода", string? stage = "В роботі",
        string? clientId = "7", string? clientName = "Іван Петренко", decimal? total = 500m,
        DateTimeOffset? created = null, params KeepinCrmAgreementJob[] jobs) =>
        new(id, title, total, "UAH", stage, "Продажі", "Олена", clientId, clientName, null, null,
            created ?? Now.AddDays(-id), Now.AddDays(-id).AddHours(1), null, jobs);

    public static KeepinCrmAgreementJob Job(string title = "Книга", decimal quantity = 2m, decimal price = 123.12m) =>
        new(title, "129", quantity, price, quantity * price);

    public void Dispose() => _connection.Dispose();
}
