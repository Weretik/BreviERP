using Correspondence.Application.Abstractions;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Domain.Letters.ValueObjects;

namespace UnitTests.Correspondence.Application.Support;

/// <summary>Mailboxes at Google in memory: the refresh token names the mailbox and is its access token too.</summary>
internal sealed class FakeGmail : IGmailReader
{
    public Dictionary<string, List<LetterFacts>> Letters { get; } = [];
    public HashSet<string> Withdrawn { get; } = [];
    public HashSet<string> Unreadable { get; } = [];
    public Dictionary<string, GmailFile> Files { get; } = [];
    public string? ListFailure { get; set; }

    /// <summary>Gmail stops answering after this many letters are read.</summary>
    public int FailAfterLetters { get; set; } = int.MaxValue;
    public List<string> Read { get; } = [];

    public void Put(string token, params LetterFacts[] letters)
    {
        if (!Letters.TryGetValue(token, out var list)) Letters[token] = list = [];
        list.AddRange(letters);
    }

    public Task<GmailRead<string>> OpenAsync(string refreshToken, CancellationToken cancellationToken) =>
        Task.FromResult(Withdrawn.Contains(refreshToken)
            ? GmailRead.Failed<string>(GmailOutcome.AccessLost, "Google більше не дає доступу.")
            : GmailRead.Ok(refreshToken));

    public Task<GmailRead<IReadOnlyList<string>>> ListIdsAsync(string accessToken, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken) =>
        Task.FromResult(ListFailure is { } reason
            ? GmailRead.Failed<IReadOnlyList<string>>(GmailOutcome.Unavailable, reason)
            : GmailRead.Ok<IReadOnlyList<string>>((Letters.GetValueOrDefault(accessToken) ?? [])
                .Where(x => x.SentAt >= from && x.SentAt <= to).Select(x => x.GmailId).ToArray()));

    public Task<GmailRead<LetterFacts>> GetLetterAsync(string accessToken, string gmailId, CancellationToken cancellationToken)
    {
        if (Read.Count >= FailAfterLetters)
            return Task.FromResult(GmailRead.Failed<LetterFacts>(GmailOutcome.Unavailable, "Gmail не відповів."));
        Read.Add(gmailId);
        if (Unreadable.Contains(gmailId))
            return Task.FromResult(GmailRead.Failed<LetterFacts>(GmailOutcome.Unreadable, "Лист не розібрано."));
        return Task.FromResult(Letters[accessToken].FirstOrDefault(x => x.GmailId == gmailId) is { } letter
            ? GmailRead.Ok(letter)
            : GmailRead.Failed<LetterFacts>(GmailOutcome.Missing, "Листа немає."));
    }

    public Task<GmailRead<GmailFile>> GetFileAsync(string accessToken, string gmailId, string partId,
        CancellationToken cancellationToken) =>
        Task.FromResult(Files.GetValueOrDefault($"{gmailId}/{partId}") is { } file
            ? GmailRead.Ok(file)
            : GmailRead.Failed<GmailFile>(GmailOutcome.Missing, "Файла немає."));
}

internal sealed class FakeConsent : IGmailConsent
{
    public bool IsConfigured { get; set; } = true;
    public GmailRead<GmailGrant> Grant { get; set; } = GmailRead.Ok(new GmailGrant("Vadym@Brevi.test", "vadym"));

    public Uri ConsentUrl(string state) => new($"https://google.test/?state={Uri.EscapeDataString(state)}");

    public Task<GmailRead<GmailGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(Grant);

    public string ReturnUrl(string outcome, string? reason) => reason is null ? outcome : $"{outcome}:{reason}";
}

/// <summary>Reversible marks instead of encryption; «broken» cannot be read.</summary>
internal sealed class FakeProtector : IMailboxProtector
{
    public string ProtectToken(string refreshToken) => $"[{refreshToken}]";

    public string? UnprotectToken(string protectedToken) => protectedToken == "broken" ? null : protectedToken[1..^1];

    public string ProtectState(ConsentState state, TimeSpan lifetime) => $"{state.UserId}|{state.UserName}";

    public ConsentState? UnprotectState(string? state) =>
        state?.Split('|') is [var id, var name] ? new ConsentState(int.Parse(id), name) : null;
}

internal sealed class FakeMailboxStaff : IMailboxStaff
{
    public Dictionary<int, string> Names { get; } = new() { [7] = "Вадим", [8] = "Анастасія" };

    public Task<string?> FindNameAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Names.GetValueOrDefault(userId));
}
