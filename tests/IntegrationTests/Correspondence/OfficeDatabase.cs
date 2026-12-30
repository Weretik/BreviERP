using BuildingBlocks.Api.Authorization;
using BuildingBlocks.Infrastructure.Database;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Infrastructure.DependencyInjection;
using Counterparties.Infrastructure.DependencyInjection;
using Crm.Infrastructure.DependencyInjection;
using Host.Api.DependencyInjection.Modules;
using Identity.Contracts.Staff;
using Identity.Infrastructure.DependencyInjection;
using Mediator;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Reference.Infrastructure.DependencyInjection;

namespace IntegrationTests.Correspondence;

/// <summary>
/// Leads, clients and letters together on a throwaway PostgreSQL database, wired as the host wires them; only Google
/// and the staff accounts are replaced (MAIL-001).
/// </summary>
internal sealed class OfficeDatabase : IAsyncDisposable
{
    private readonly string _name;
    private readonly string _maintenance;
    private readonly IHost _host;

    private OfficeDatabase(string name, string maintenance, IHost host, FakeMail mail) =>
        (_name, _maintenance, _host, Mail) = (name, maintenance, host, mail);

    public FakeMail Mail { get; }

    public static async Task<OfficeDatabase> CreateAsync()
    {
        var source = Environment.GetEnvironmentVariable("BREVIERP_CATALOG_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(source))
            Assert.Ignore("Set BREVIERP_CATALOG_TEST_CONNECTION to a PostgreSQL connection string with CREATE DATABASE permission.");
        var name = $"brevierp_letters_{Guid.NewGuid():N}";
        var maintenance = new NpgsqlConnectionStringBuilder(source) { Database = "postgres" }.ConnectionString;
        await ExecuteAsync(maintenance, $"CREATE DATABASE \"{name}\"");

        var mail = new FakeMail();
        var builder = new HostApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = new NpgsqlConnectionStringBuilder(source) { Database = name }.ConnectionString
        });
        builder.Services.AddHttpCurrentActor();
        builder.Services.AddIdentityInfrastructure(builder.Configuration);
        builder.Services.AddReferenceInfrastructure(builder.Configuration);
        builder.Services.AddCrmInfrastructure(builder.Configuration);
        builder.Services.AddCounterpartiesInfrastructure(builder.Configuration);
        builder.Services.AddCorrespondenceInfrastructure(builder.Configuration);
        builder.Services.AddMediatorPipeline();
        builder.Services.Replace(ServiceDescriptor.Singleton<IGmailReader>(mail));
        builder.Services.Replace(ServiceDescriptor.Singleton<IGmailConsent>(mail));
        builder.Services.Replace(ServiceDescriptor.Singleton<IStaffDirectory>(new Office()));
        var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();
        foreach (var migrator in scope.ServiceProvider.GetServices<IDatabaseMigrator>())
            await migrator.MigrateAsync(CancellationToken.None);
        return new OfficeDatabase(name, maintenance, host, mail);
    }

    /// <summary>One request in its own scope.</summary>
    public async Task<T> SendAsync<T>(ICommand<T> command)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command);
    }

    public async Task<T> AskAsync<T>(IQuery<T> query)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(query);
    }

    public string ProtectState(int userId)
    {
        using var scope = _host.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IMailboxProtector>()
            .ProtectState(new ConsentState(userId, "Олена"), TimeSpan.FromMinutes(5));
    }

    public async ValueTask DisposeAsync()
    {
        _host.Dispose();
        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(_maintenance, $"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)");
    }

    private static async Task ExecuteAsync(string connection, string sql)
    {
        await using var db = new NpgsqlConnection(connection);
        await db.OpenAsync();
        await using var command = new NpgsqlCommand(sql, db);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>One manager; no accounts are made in Identity.</summary>
    private sealed class Office : IStaffDirectory
    {
        private static readonly StaffAccount Seller =
            new(LettersPersistenceTests.Seller, "Анастасія", null, null, false, [StaffRoles.Manager]);

        public Task<StaffAccount?> FindAsync(int userId, CancellationToken cancellationToken) =>
            Task.FromResult(userId == Seller.Id ? Seller : null);

        public Task<StaffAccount?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
            Task.FromResult<StaffAccount?>(null);

        public Task<IReadOnlyList<StaffAccount>> ListActiveAsync(IReadOnlyCollection<string> roles,
            CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<StaffAccount>>([Seller]);

        public Task<IReadOnlyList<StaffAccount>> ListByIdsAsync(IReadOnlyCollection<int> userIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<StaffAccount>>(userIds.Contains(Seller.Id) ? [Seller] : []);
    }
}
