using System.Net;
using Correspondence.Application.Abstractions.Gmail;
using Correspondence.Infrastructure.Integrations.Gmail;
using Microsoft.Extensions.Time.Testing;

namespace UnitTests.Correspondence.Gmail;

/// <summary>The Gmail API on a fake HTTP handler (MAIL-001 R-12–R-15).</summary>
public sealed class GmailReaderTests
{
    private static readonly DateTimeOffset From = DateTimeOffset.FromUnixTimeSeconds(1766000000);
    private FakeGoogleHandler _google = null!;
    private GmailReader _reader = null!;

    [SetUp]
    public void SetUp()
    {
        _google = new FakeGoogleHandler();
        var time = new FakeTimeProvider();
        _reader = new GmailReader(new HttpClient(_google), FakeGoogleHandler.Settings, new GmailPace(time), time);
    }

    [TearDown]
    public void TearDown() => _google.Dispose();

    [Test]
    public async Task A_window_is_listed_by_seconds_over_all_pages()
    {
        _google.Answer("""{"messages":[{"id":"a"},{"id":"b"}],"nextPageToken":"p2"}""");
        _google.Answer("""{"messages":[{"id":"c"}]}""");

        var read = await _reader.ListIdsAsync("access", From, From.AddDays(7), CancellationToken.None);

        Assert.That(read.Value, Is.EqualTo(new[] { "a", "b", "c" }));
        Assert.That(Uri.UnescapeDataString(_google.Requests[0].Url.Query),
            Does.Contain("after:1766000000 before:1766604801 -in:drafts -in:chats"));
        Assert.That(_google.Requests[1].Url.Query, Does.Contain("pageToken=p2"));
        Assert.That(_google.Requests[0].Token, Is.EqualTo("access"));
    }

    [Test]
    public async Task An_empty_window_has_no_letters()
    {
        _google.Answer("""{"resultSizeEstimate":0}""");
        Assert.That((await _reader.ListIdsAsync("access", From, From.AddDays(7), CancellationToken.None)).Value, Is.Empty);
    }

    [Test]
    public async Task A_busy_gmail_is_asked_once_more()
    {
        _google.Answer("{}", HttpStatusCode.TooManyRequests);
        _google.Answer("""{"messages":[{"id":"a"}]}""");
        Assert.That((await _reader.ListIdsAsync("access", From, From.AddDays(7), CancellationToken.None)).IsOk, Is.True);

        _google.Answer("""{"error":{"errors":[{"reason":"userRateLimitExceeded"}]}}""", HttpStatusCode.Forbidden);
        _google.Answer("{}", HttpStatusCode.ServiceUnavailable);
        var failed = await _reader.ListIdsAsync("access", From, From.AddDays(7), CancellationToken.None);
        Assert.That(failed.Outcome, Is.EqualTo(GmailOutcome.Unavailable));
        Assert.That(_google.Requests, Has.Count.EqualTo(4));
    }

    [TestCase(HttpStatusCode.NotFound, "{}", GmailOutcome.Missing)]
    [TestCase(HttpStatusCode.Forbidden, """{"error":{"status":"PERMISSION_DENIED","details":[{"reason":"ACCESS_TOKEN_SCOPE_INSUFFICIENT"}]}}""", GmailOutcome.AccessLost)]
    [TestCase(HttpStatusCode.Forbidden, """{"error":{"errors":[{"reason":"accessNotConfigured"}]}}""", GmailOutcome.Unavailable)]
    [TestCase(HttpStatusCode.OK, "not json", GmailOutcome.Unreadable)]
    [TestCase(HttpStatusCode.OK, """{"id":"a","payload":{"mimeType":"text/plain"}}""", GmailOutcome.Unreadable)]
    public async Task A_letter_that_cannot_be_read_says_why(HttpStatusCode status, string body, GmailOutcome expected)
    {
        _google.Answer(body, status);
        var read = await _reader.GetLetterAsync("access", "a", CancellationToken.None);
        Assert.That(read.Outcome, Is.EqualTo(expected));
        Assert.That(read.Reason, Is.Not.Empty.And.Not.Contain("access"));
    }

    [Test]
    public async Task A_file_is_found_by_its_part_in_the_letter_read_again()
    {
        _google.Answer("""
            {"id":"a","payload":{"mimeType":"multipart/mixed","parts":[
              {"partId":"1","mimeType":"application/pdf","filename":"a.pdf","body":{"attachmentId":"fresh","size":3}}]}}
            """);
        _google.Answer("""{"size":3,"data":"AQID"}""");

        var file = await _reader.GetFileAsync("access", "a", "1", CancellationToken.None);

        Assert.That(file.Value!.Content, Is.EqualTo(new byte[] { 1, 2, 3 }));
        Assert.That(_google.Requests[1].Url.AbsolutePath, Does.EndWith("/messages/a/attachments/fresh"));
    }

    [Test]
    public async Task A_withdrawn_consent_differs_from_a_wrong_key()
    {
        _google.Answer("""{"access_token":"at-1"}""");
        Assert.That((await _reader.OpenAsync("refresh-1", CancellationToken.None)).Value, Is.EqualTo("at-1"));
        Assert.That(_google.Requests[0].Body, Does.Contain("grant_type=refresh_token").And.Contain("refresh_token=refresh-1"));

        _google.Answer("""{"error":"invalid_grant"}""", HttpStatusCode.BadRequest);
        Assert.That((await _reader.OpenAsync("refresh-1", CancellationToken.None)).Outcome, Is.EqualTo(GmailOutcome.AccessLost));

        _google.Answer("""{"error":"invalid_client"}""", HttpStatusCode.Unauthorized);
        Assert.That((await _reader.OpenAsync("refresh-1", CancellationToken.None)).Outcome, Is.EqualTo(GmailOutcome.Unavailable));
    }

    [Test]
    public async Task Letters_are_read_at_the_set_pace()
    {
        var time = new FakeTimeProvider();
        var pace = new GmailPace(time);
        await pace.WaitAsync(60, CancellationToken.None);
        var second = pace.WaitAsync(60, CancellationToken.None);
        Assert.That(second.IsCompleted, Is.False);
        time.Advance(TimeSpan.FromSeconds(1));
        await second;
    }
}
