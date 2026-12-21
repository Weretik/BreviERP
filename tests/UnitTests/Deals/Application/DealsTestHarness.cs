using Ardalis.Result;
using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Abstractions.Identity;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.CreateDeal;
using Deals.Application.Features.Deals.Commands.DeleteDeal;
using Deals.Application.Features.Deals.Commands.EditDeal;
using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Queries.GetDeal;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Deals.Application.Features.Stages.Commands.SaveDealStages;
using Deals.Domain.Stages;
using Deals.Infrastructure.Persistence;
using Deals.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using UnitTests.Platform.KeepinCrm;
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

internal sealed class FakeDealCustomerLookup : IDealCustomerLookup
{
    public Dictionary<Guid, string> Active { get; } = [];

    /// <summary>A card and what its deals may carry: merged clients and names.</summary>
    public Dictionary<Guid, DealCustomerLink> Links { get; } = [];

    public Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(Active.TryGetValue(publicId, out var name) ? new DealCustomerMatch(publicId, name) : null);

    public Dictionary<Guid, List<DealLegalEntityMatch>> LegalEntities { get; } = [];

    public Task<DealLegalEntityMatch?> FindLegalEntityAsync(Guid customerId, Guid legalEntityId, CancellationToken cancellationToken) =>
        Task.FromResult(LegalEntities.GetValueOrDefault(customerId)?.SingleOrDefault(x => x.Id == legalEntityId));

    public Task<DealCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken) =>
        Task.FromResult(Links.TryGetValue(publicId, out var link) ? link : null);
}

internal sealed class FakeDealStaff : IDealStaffLookup
{
    public List<DealStaffMember> Active { get; } = [];

    public Task<IReadOnlyList<DealStaffMember>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DealStaffMember>>(Active.OrderBy(x => x.Name).ToList());

    public Task<DealStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Active.SingleOrDefault(x => x.Id == userId));
}

/// <summary>«Угоди» on SQLite in memory with a fake clock, a fake KeepinCRM, client lookup and the shared read lock.</summary>
internal sealed class DealsTestHarness : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    /// <summary>«Етапи угод» every test starts with (DEAL-003 D2).</summary>
    public static readonly string[] Stages = ["Нове", "В роботі", "Оплачено", "Перший", "Другий", "Змінено"];

    private readonly SqliteConnection _connection;

    public DealsTestHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _connection.WithSearch();
        using var db = NewContext();
        db.Database.EnsureCreated();
        for (var i = 0; i < Stages.Length; i++) db.DealStages.Add(DealStage.Create(Stages[i], i + 1, Now));
        db.SaveChanges();
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakeAgreementSource Source { get; } = new();
    public FakeCustomerLookup Customers { get; } = new();
    public FakeKeepinCrmReadLock Lock { get; } = new();
    public FakeDealCustomerLookup ActiveCustomers { get; } = new();
    public FakeDealStaff Staff { get; } = new();

    public DealsDbContext NewContext() =>
        new(new DbContextOptionsBuilder<DealsDbContext>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    public void KeepinCrmReturns(params KeepinCrmAgreement[] agreements) =>
        Source.Answer = KeepinCrmAgreementsResult.Success(agreements);

    /// <summary>One import in its own unit of work, as each request has.</summary>
    public async Task<Result<ImportDealsFromKeepinCrmResponse>> ImportAsync()
    {
        await using var db = NewContext();
        return await new ImportDealsFromKeepinCrmHandler(Lock, Source, Customers, Staff, new DealRepository(db), db, Time)
            .Handle(new ImportDealsFromKeepinCrmCommand(), CancellationToken.None);
    }

    /// <summary>«Нова угода» in its own unit of work.</summary>
    public async Task<Result<DealDetailDto>> CreateAsync(DealInput input, Guid? requestId = null)
    {
        await using var db = NewContext();
        return await new CreateDealHandler(new DealRepository(db), db, ActiveCustomers, Staff, Time)
            .Handle(new CreateDealCommand(input, requestId), CancellationToken.None);
    }

    /// <summary>«Редагувати» in its own unit of work.</summary>
    public async Task<Result<DealDetailDto>> EditAsync(Guid id, int version, DealInput input)
    {
        await using var db = NewContext();
        return await new EditDealHandler(new DealRepository(db), db, ActiveCustomers, Staff, Time)
            .Handle(new EditDealCommand(id, version, input), CancellationToken.None);
    }

    /// <summary>«Видалити» in its own unit of work.</summary>
    public async Task<Result> DeleteAsync(Guid id, int version)
    {
        await using var db = NewContext();
        return await new DeleteDealHandler(new DealRepository(db), db, Time)
            .Handle(new DeleteDealCommand(id, version), CancellationToken.None);
    }

    /// <summary>«Етапи угод» saved in its own unit of work.</summary>
    public async Task<Result<DealStagesDto>> SaveStagesAsync(params string[] names)
    {
        await using var db = NewContext();
        return await new SaveDealStagesHandler(db, Time).Handle(new SaveDealStagesCommand(names), CancellationToken.None);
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
