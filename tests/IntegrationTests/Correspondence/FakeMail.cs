using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Domain.Letters.Enums;
using Correspondence.Domain.Letters.ValueObjects;

namespace IntegrationTests.Correspondence;

/// <summary>One mailbox at Google in memory: the consent of <see cref="Address"/> and its letters.</summary>
internal sealed class FakeMail : IGmailReader, IGmailConsent
{
    public const string Address = "manager@brevi.test";

    public List<LetterFacts> Letters { get; } = [];

    public bool IsConfigured => true;

    public LetterFacts Incoming(string id, string from, string subject, DateTimeOffset at) => new(id, $"<{id}@mail.test>", at,
        false, subject, subject, "Текст", [new(ParticipantRole.From, from, "Олена Коваль"), new(ParticipantRole.To, Address, null)], []);

    public LetterFacts Outgoing(string id, string to, string subject, DateTimeOffset at) => new(id, $"<{id}@mail.test>", at,
        true, subject, subject, "Текст", [new(ParticipantRole.From, Address, null), new(ParticipantRole.To, to, null)], []);

    public Uri ConsentUrl(string state) => new($"https://google.test/?state={Uri.EscapeDataString(state)}");

    public Task<GmailRead<GmailGrant>> ExchangeCodeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(GmailRead.Ok(new GmailGrant(Address, "refresh")));

    public string ReturnUrl(string outcome, string? reason) => $"{outcome}:{reason}";

    public Task<GmailRead<string>> OpenAsync(string refreshToken, CancellationToken cancellationToken) =>
        Task.FromResult(GmailRead.Ok("access"));

    public Task<GmailRead<IReadOnlyList<string>>> ListIdsAsync(string accessToken, DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken) =>
        Task.FromResult(GmailRead.Ok<IReadOnlyList<string>>(Letters.Where(x => x.SentAt >= from && x.SentAt <= to)
            .Select(x => x.GmailId).ToArray()));

    public Task<GmailRead<LetterFacts>> GetLetterAsync(string accessToken, string gmailId, CancellationToken cancellationToken) =>
        Task.FromResult(GmailRead.Ok(Letters.Single(x => x.GmailId == gmailId)));

    public Task<GmailRead<GmailFile>> GetFileAsync(string accessToken, string gmailId, string partId,
        CancellationToken cancellationToken) =>
        Task.FromResult(GmailRead.Failed<GmailFile>(GmailOutcome.Missing, "Файла немає."));
}
