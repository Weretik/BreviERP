using Ardalis.Result;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Time.Testing;
using Telephony.Application.Abstractions.Binotel;
using Telephony.Application.Abstractions.People;
using Telephony.Application.Features.Calls.Commands.RecordBinotelCall;
using Telephony.Application.Features.Calls.Commands.SyncBinotelCalls;
using Telephony.Domain.Calls;
using Telephony.Domain.Calls.ValueObjects;
using Telephony.Infrastructure.Persistence;
using Telephony.Infrastructure.Persistence.Repositories;
using UnitTests.TestSupport;

namespace UnitTests.Telephony.Application;

internal sealed class FakeBinotelSettings : IBinotelSettings
{
    public bool ApiConfigured { get; set; } = true;
    public bool WebhookConfigured { get; set; } = true;
    public string Token { get; set; } = "token-1";
    public string? Company { get; set; }

    public bool WebhookTokenMatches(string? token) => WebhookConfigured && token == Token;
    public bool CompanyAllowed(string? companyId) => Company is null || Company == companyId;
    public bool AddressAllowed(string? address) => true;
}

internal sealed class FakeBinotelApi : IBinotelApi
{
    /// <summary>Answers by window start; a window without an answer has no calls.</summary>
    public Dictionary<DateTimeOffset, BinotelCallsRead> Windows { get; } = [];
    public string? FailFrom { get; set; }
    public int FailAfter { get; set; } = int.MaxValue;
    public List<(DateTimeOffset From, DateTimeOffset To)> Asked { get; } = [];
    public BinotelRecordingRead Recording { get; set; } = new("https://records.binotel.com/1.mp3", null);
    public List<BinotelCallId> RecordingsAsked { get; } = [];

    public Task<BinotelCallsRead> ListCallsAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken)
    {
        Asked.Add((from, to));
        if (FailFrom is not null && Asked.Count > FailAfter) return Task.FromResult(BinotelCallsRead.Unavailable(FailFrom));
        return Task.FromResult(Windows.GetValueOrDefault(from) ?? new BinotelCallsRead([], [], null));
    }

    public Task<BinotelRecordingRead> GetRecordingAsync(BinotelCallId id, CancellationToken cancellationToken)
    {
        RecordingsAsked.Add(id);
        return Task.FromResult(Recording);
    }
}

internal sealed class FakePhoneLookup : ICustomerPhoneLookup
{
    public Dictionary<Guid, IReadOnlyList<string>> Phones { get; } = [];

    public Task<IReadOnlyList<string>?> FindPhonesAsync(Guid customerPublicId, CancellationToken cancellationToken) =>
        Task.FromResult(Phones.GetValueOrDefault(customerPublicId));
}

internal sealed class FakeStaff : ITelephonyStaff
{
    public List<TelephonyStaffMember> Members { get; } = [new(7, "Олена Коваль"), new(8, "Ігор Мельник")];

    public Task<IReadOnlyList<TelephonyStaffMember>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<TelephonyStaffMember>>(Members);

    public Task<TelephonyStaffMember?> FindActiveAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Members.FirstOrDefault(x => x.Id == userId));
}

/// <summary>«Дзвінки» on SQLite in memory with a fake clock, a fake Binotel, client phones and staff.</summary>
internal sealed class TelephonyTestHarness : IDisposable
{
    public static readonly DateTimeOffset Now = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection;

    public TelephonyTestHarness()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        using var db = NewContext();
        db.Database.EnsureCreated();
    }

    public FakeTimeProvider Time { get; } = new(Now);
    public FakeBinotelSettings Settings { get; } = new();
    public FakeBinotelApi Binotel { get; } = new();
    public FakePhoneLookup Customers { get; } = new();
    public FakeStaff Staff { get; } = new();

    public TelephonyDbContext NewContext() =>
        new(new DbContextOptionsBuilder<TelephonyDbContext>().UseSqlite(_connection)
            .ReplaceService<IModelCustomizer, SqliteInstantsCustomizer>().Options);

    /// <summary>One webhook call in its own unit of work, as each request has.</summary>
    public async Task<Result<RecordBinotelCallResponse>> RecordAsync(CallFacts facts)
    {
        await using var db = NewContext();
        return await new RecordBinotelCallHandler(new CallRepository(db), db, Time)
            .Handle(new RecordBinotelCallCommand(facts), CancellationToken.None);
    }

    /// <summary>One step of «Дзвінки Binotel» in its own unit of work.</summary>
    public async Task<Result<SyncBinotelCallsResponse>> SyncAsync(int maxWindows = SyncBinotelCallsCommand.DefaultWindows)
    {
        await using var db = NewContext();
        return await new SyncBinotelCallsHandler(Settings, Binotel, new CallRepository(db), new CallSyncRepository(db), db,
                Time)
            .Handle(new SyncBinotelCallsCommand(maxWindows), CancellationToken.None);
    }

    public void Dispose() => _connection.Dispose();
}
