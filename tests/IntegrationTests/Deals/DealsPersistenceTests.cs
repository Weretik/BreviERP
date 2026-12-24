using Ardalis.Result;
using BuildingBlocks.Domain.Identifiers.People;
using Deals.Application.Abstractions.Counterparties;
using Deals.Application.Abstractions.Identity;
using Deals.Application.Abstractions.KeepinCrm;
using Deals.Application.Features.Deals.Commands.CreateDeal;
using Deals.Application.Features.Deals.Commands.DeleteDeal;
using Deals.Application.Features.Deals.Commands.EditDeal;
using Deals.Application.Features.Deals.Commands.Shared;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm;
using Deals.Application.Features.Deals.Commands.ImportDealsFromKeepinCrm.Source;
using Deals.Application.Features.Deals.Queries.GetDeals;
using Deals.Application.Features.Stages.Commands.SaveDealStages;
using BuildingBlocks.Infrastructure.KeepinCrm;
using Deals.Infrastructure.Persistence;
using Deals.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace IntegrationTests.Deals;

/// <summary>
/// «Угоди» on PostgreSQL (DEAL-001, DEAL-002): the migrations on an empty database, the import upsert with line
/// replacement, the Cyrillic word search on the trigram column, one KeepinCRM run at a time under the shared advisory
/// lock, a deal made and edited in Brevi that the import then leaves alone, a deleted deal the import does not bring
/// back, and the stage list filled from the deals by the DEAL-003 migration.
/// </summary>
[NonParallelizable]
public sealed class DealsPersistenceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);
    private string _databaseName = null!;
    private string _connection = null!;
    private string _maintenance = null!;

    private sealed class Source : IKeepinCrmAgreementSource
    {
        public KeepinCrmAgreementsResult Answer { get; set; } = KeepinCrmAgreementsResult.Success([]);
        public Task<KeepinCrmAgreementsResult> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult(Answer);
    }

    private sealed class NoClients : IKeepinCrmCustomerLookup
    {
        public Task<IReadOnlyDictionary<string, KeepinCrmCustomerMatch>> FindAsync(IReadOnlyCollection<string> ids,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<string, KeepinCrmCustomerMatch>>(new Dictionary<string, KeepinCrmCustomerMatch>());
    }

    private sealed class OneClient : IDealCustomerLookup
    {
        public static readonly Guid Id = Guid.Parse("0193a1b2-0000-7000-8000-0000000000dd");

        public Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
            Task.FromResult(publicId == Id ? new DealCustomerMatch(Id, "ТОВ «Брев»") : null);

        public Task<DealLegalEntityMatch?> FindLegalEntityAsync(Guid customerId, Guid legalEntityId,
            CancellationToken cancellationToken) => Task.FromResult<DealLegalEntityMatch?>(null);

        public Task<DealCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken) =>
            Task.FromResult(publicId == Id ? new DealCustomerLink([Id], ["ТОВ «Брев»"]) : null);
    }

    private sealed class NamedClient : IDealCustomerLookup
    {
        public static readonly Guid Id = Guid.Parse("0193a1b2-0000-7000-8000-0000000000ee");

        public Task<DealCustomerMatch?> FindActiveAsync(Guid publicId, CancellationToken cancellationToken) =>
            Task.FromResult<DealCustomerMatch?>(null);

        public Task<DealLegalEntityMatch?> FindLegalEntityAsync(Guid customerId, Guid legalEntityId,
            CancellationToken cancellationToken) => Task.FromResult<DealLegalEntityMatch?>(null);

        public Task<DealCustomerLink?> FindLinkAsync(Guid publicId, CancellationToken cancellationToken) =>
            Task.FromResult<DealCustomerLink?>(publicId == Id ? new DealCustomerLink([Id], ["Іван"]) : null);
    }

    private sealed class OneManager : IDealStaffLookup
    {
        private static readonly DealStaffMember Olena = new(5, "Олена");

        public Task<IReadOnlyList<DealStaffMember>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DealStaffMember>>([Olena]);

        public Task<DealStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(userId == Olena.Id ? Olena : null);
    }

    private sealed class FixedTime : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [SetUp]
    public async Task CreateDatabase()
    {
        var connection = Environment.GetEnvironmentVariable("BREVIERP_CATALOG_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
            Assert.Ignore("Set BREVIERP_CATALOG_TEST_CONNECTION to a PostgreSQL connection string with CREATE DATABASE permission.");
        _databaseName = $"brevierp_deals_{Guid.NewGuid():N}";
        var builder = new NpgsqlConnectionStringBuilder(connection);
        _maintenance = new NpgsqlConnectionStringBuilder(builder.ConnectionString) { Database = "postgres" }.ConnectionString;
        builder.Database = _databaseName;
        _connection = builder.ConnectionString;
        await ExecuteMaintenanceAsync($"CREATE DATABASE \"{_databaseName}\"");
        await using var db = Context();
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
    }

    [TearDown]
    public async Task DropDatabase()
    {
        if (_maintenance is null) return;
        NpgsqlConnection.ClearAllPools();
        await ExecuteMaintenanceAsync($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)");
    }

    [Test]
    public async Task Import_upserts_by_agreement_and_replaces_lines()
    {
        var source = new Source();
        source.Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "В роботі", "Книга"), Agreement(2, "Нова", "Ручка")]);
        Assert.That((await ImportAsync(source)).Value.Added, Is.EqualTo(2));

        source.Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "Виконано", "Зошит"), Agreement(2, "Нова", "Ручка")]);
        var second = (await ImportAsync(source)).Value;
        var third = (await ImportAsync(source)).Value;

        await using var db = Context();
        var lines = await db.Deals.AsNoTracking().SelectMany(x => x.Lines).Select(x => x.Title).OrderBy(x => x).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That((second.Added, second.Updated, second.Unchanged), Is.EqualTo((0, 1, 1)));
            Assert.That((third.Added, third.Updated, third.Unchanged), Is.EqualTo((0, 0, 2)));
            Assert.That(db.Deals.Count(), Is.EqualTo(2));
            Assert.That(lines, Is.EqualTo(new[] { "Зошит", "Ручка" }));
        });
    }

    [Test]
    public async Task A_client_card_lists_unlinked_deals_by_its_name_with_totals()
    {
        await ImportAsync(new Source
        {
            Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "В роботі", "Книга"), Agreement(2, "Нова", "Ручка")])
        });
        await using var db = Context();

        var page = await new GetDealsHandler(db, new NamedClient(), new OneManager()).Handle(
            new GetDealsQuery(CustomerId: NamedClient.Id), CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(page.Value.Total, Is.EqualTo(2), "KeepinCRM deals of «Іван», not in Brevi when imported");
            Assert.That(page.Value.Totals, Is.EqualTo(new[] { new DealCurrencyTotal("UAH", 2, 200m) }));
        });
    }

    [Test]
    public async Task The_responsible_filter_finds_deals_that_carry_only_the_name()
    {
        await ImportAsync(new Source { Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "Нова", "Ручка")]) });
        await using var db = Context();
        await db.Deals.ExecuteUpdateAsync(x => x.SetProperty(d => d.ResponsibleUserId, (UserId?)null));

        var page = await new GetDealsHandler(db, new OneClient(), new OneManager()).Handle(
            new GetDealsQuery(ResponsibleUserId: 5), CancellationToken.None);

        Assert.That(page.Value.Total, Is.EqualTo(1));
    }

    [Test]
    public async Task Search_matches_cyrillic_words_in_any_case()
    {
        var source = new Source
        {
            Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "В роботі", "Книга", "Пошиття курток для ТОВ «Брев»")])
        };
        await ImportAsync(source);
        await using var db = Context();

        var found = await new GetDealsHandler(db, new OneClient(), new OneManager()).Handle(new GetDealsQuery(Search: "КУРТОК брев"), CancellationToken.None);
        var missed = await new GetDealsHandler(db, new OneClient(), new OneManager()).Handle(new GetDealsQuery(Search: "халати"), CancellationToken.None);

        Assert.That((found.Value.Total, missed.Value.Total), Is.EqualTo((1, 0)));
    }

    [Test]
    public async Task A_second_keepincrm_run_does_not_get_the_shared_lock_until_the_first_ends()
    {
        var held = await new KeepinCrmReadLock(_connection).TryAcquireAsync(CancellationToken.None);
        var refused = await new KeepinCrmReadLock(_connection).TryAcquireAsync(CancellationToken.None);
        await held!.DisposeAsync();
        await using var after = await new KeepinCrmReadLock(_connection).TryAcquireAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(refused, Is.Null);
            Assert.That(after, Is.Not.Null);
        });
    }

    [Test]
    public async Task A_deal_made_once_per_request_and_edited_in_Brevi_is_kept_by_the_import()
    {
        var requestId = Guid.NewGuid();
        await using (var db = Context())
            await new SaveDealStagesHandler(db, new FixedTime())
                .Handle(new SaveDealStagesCommand(["Нове", "Змінено в Brevi"]), CancellationToken.None);
        var input = new DealInput("Пошиття курток", OneClient.Id, 5, null, "Нове", 0m, null, 0m, null, null, null, null,
            [new DealLineInput("Куртка", null, 2m, 450m)]);
        DealDetailId created;
        await using (var db = Context())
        {
            var first = await new CreateDealHandler(new DealRepository(db), db, new OneClient(), new OneManager(), new FixedTime())
                .Handle(new CreateDealCommand(input, requestId), CancellationToken.None);
            created = new DealDetailId(first.Value.Id, first.Value.Version);
        }

        await using (var db = Context())
        {
            var repeat = await new CreateDealHandler(new DealRepository(db), db, new OneClient(), new OneManager(), new FixedTime())
                .Handle(new CreateDealCommand(input, requestId), CancellationToken.None);
            Assert.That(repeat.Value.Id, Is.EqualTo(created.Id));
        }

        var source = new Source { Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "Нове", "Книга")]) };
        await ImportAsync(source);
        await using (var db = Context())
        {
            var imported = await db.Deals.AsNoTracking().SingleAsync(x => x.KeepinCrmAgreementId != null);
            var edited = await new EditDealHandler(new DealRepository(db), db, new OneClient(), new OneManager(), new FixedTime())
                .Handle(new EditDealCommand(imported.Id.Value, imported.Version,
                    input with { CustomerId = null, StageName = "Змінено в Brevi", Lines = [] }), CancellationToken.None);
            Assert.That(edited.IsSuccess, Is.True, string.Join(' ', edited.Errors));
        }

        source.Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "Виконано", "Зошит")]);
        var again = (await ImportAsync(source)).Value;

        await using var check = Context();
        var stages = await check.Deals.AsNoTracking().OrderBy(x => x.KeepinCrmAgreementId).Select(x => x.StageName)
            .ToListAsync();
        var list = await check.DealStages.AsNoTracking().OrderBy(x => x.Position).Select(x => x.Name).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(again.ChangedInBrevi, Is.EqualTo(1));
            Assert.That(stages, Is.EquivalentTo(new[] { "Нове", "Змінено в Brevi" }));
            Assert.That(check.Deals.Count(x => x.RequestId == requestId), Is.EqualTo(1));
            Assert.That(list, Is.EqualTo(new[] { "Нове", "Змінено в Brevi", "Виконано" }));
        });
    }

    [Test]
    public async Task A_deleted_deal_is_hidden_and_the_import_does_not_bring_it_back()
    {
        var source = new Source { Answer = KeepinCrmAgreementsResult.Success([Agreement(1, "Нове", "Книга")]) };
        await ImportAsync(source);
        await using (var db = Context())
        {
            var deal = await db.Deals.AsNoTracking().SingleAsync();
            var deleted = await new DeleteDealHandler(new DealRepository(db), db, new FixedTime())
                .Handle(new DeleteDealCommand(deal.Id.Value, deal.Version), CancellationToken.None);
            Assert.That(deleted.IsSuccess, Is.True, string.Join(' ', deleted.Errors));
        }

        var again = (await ImportAsync(source)).Value;

        await using var check = Context();
        Assert.Multiple(() =>
        {
            Assert.That((again.Added, again.DeletedInBrevi), Is.EqualTo((0, 1)));
            Assert.That(check.Deals.Count(), Is.Zero);
            Assert.That(check.Deals.IgnoreQueryFilters().Count(x => x.DeletedAt != null), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task The_migration_fills_the_stage_list_from_the_deals_each_name_once()
    {
        await using (var db = Context())
        {
            await db.GetService<IMigrator>().MigrateAsync("20261213155439_AddDealEditing");
            await db.Database.ExecuteSqlRawAsync("""
                INSERT INTO deals."Deals" ("Id", "Title", "StageName", "Total", "Currency", "OpenedAt", "CreatedAt",
                    "UpdatedAt", "Version")
                VALUES (gen_random_uuid(), 'А', 'Узгодження', 0, 'UAH', now(), now(), now(), 0),
                       (gen_random_uuid(), 'Б', 'узгодження', 0, 'UAH', now(), now(), now(), 0),
                       (gen_random_uuid(), 'В', 'В роботі', 0, 'UAH', now(), now(), now(), 0),
                       (gen_random_uuid(), 'Г', NULL, 0, 'UAH', now(), now(), now(), 0);
                """);
            await db.Database.MigrateAsync();
        }

        await using var check = Context();
        var list = await check.DealStages.AsNoTracking().OrderBy(x => x.Position).Select(x => x.Name).ToListAsync();
        Assert.That(list, Is.EqualTo(new[] { "В роботі", "Узгодження" }).IgnoreCase);
    }

    private sealed record DealDetailId(Guid Id, int Version);

    private async Task<Result<ImportDealsFromKeepinCrmResponse>> ImportAsync(IKeepinCrmAgreementSource source)
    {
        await using var db = Context();
        return await new ImportDealsFromKeepinCrmHandler(new KeepinCrmReadLock(_connection), source, new NoClients(),
                new OneManager(), new DealRepository(db), db, new FixedTime())
            .Handle(new ImportDealsFromKeepinCrmCommand(), CancellationToken.None);
    }

    private static KeepinCrmAgreement Agreement(long id, string stage, string line, string title = "Угода") =>
        new(id, title, 100m, "UAH", stage, "Продажі", "Олена", "7", "Іван", null, null, Now.AddDays(-id), Now, null,
            [new KeepinCrmAgreementJob(line, "1", 1m, 100m, 100m)]);

    private DealsDbContext Context() => new(new DbContextOptionsBuilder<DealsDbContext>()
        .UseNpgsql(_connection, x => x.MigrationsHistoryTable("__EFMigrationsHistory", DealsDbContext.Schema)).Options);

    private async Task ExecuteMaintenanceAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_maintenance);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
