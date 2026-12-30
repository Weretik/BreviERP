using System.Text;
using System.Text.Json;
using Correspondence.Domain.Letters.Enums;
using Correspondence.Domain.Letters.ValueObjects;
using Correspondence.Infrastructure.Integrations.Gmail.Letters;

namespace UnitTests.Correspondence.Gmail;

/// <summary>Messages of the Gmail API as letters (MAIL-001 R-01, SC-14).</summary>
public sealed class GmailLetterParserTests
{
    private static string Data(string text, Encoding? encoding = null) =>
        Convert.ToBase64String((encoding ?? Encoding.UTF8).GetBytes(text)).Replace('+', '-').Replace('/', '_').TrimEnd('=');

    private static LetterFacts Parse(string payload, string labels = "\"INBOX\"") =>
        GmailLetterParser.Parse(JsonSerializer.Deserialize<GmailMessage>($$$"""
            {"id":"18c","labelIds":[{{{labels}}}],"snippet":"Ціна &quot;на&quot; футболки","internalDate":"1766223000000","payload":{{{payload}}}}
            """)!);

    [Test]
    public void Headers_time_direction_and_text_of_a_simple_letter()
    {
        var letter = Parse($$$"""
            {"mimeType":"text/plain","headers":[
              {"name":"Message-Id","value":"<abc@mail>"},
              {"name":"Subject","value":"=?UTF-8?B?{{{Convert.ToBase64String(Encoding.UTF8.GetBytes("Запит"))}}}?= ціни"},
              {"name":"From","value":"\"Коваль, Олена\" <Olena@Client.ua>"},
              {"name":"To","value":"vadym@brevi.test, Відділ: a@x.ua, b@x.ua;"},
              {"name":"Cc","value":"c@x.ua"}],
             "body":{"size":5,"data":"{{{Data("Добрий день")}}}"}}
            """, "\"SENT\"");

        Assert.Multiple(() =>
        {
            Assert.That((letter.GmailId, letter.MessageId, letter.IsSent), Is.EqualTo(("18c", "<abc@mail>", true)));
            Assert.That(letter.SentAt, Is.EqualTo(DateTimeOffset.FromUnixTimeSeconds(1766223000)));
            Assert.That((letter.Subject, letter.Body, letter.Snippet), Is.EqualTo(("Запит ціни", "Добрий день", "Ціна \"на\" футболки")));
            Assert.That(letter.Participants.Select(x => (x.Role, x.Address)), Is.EqualTo(new[]
            {
                (ParticipantRole.From, "Olena@Client.ua"), (ParticipantRole.To, "vadym@brevi.test"),
                (ParticipantRole.To, "a@x.ua"), (ParticipantRole.To, "b@x.ua"), (ParticipantRole.Cc, "c@x.ua")
            }));
            Assert.That(letter.Participants[0].Name, Is.EqualTo("Коваль, Олена"));
        });
    }

    [Test]
    public void SC14_an_html_letter_is_plain_text_without_markup_scripts_and_pictures()
    {
        const string html = """
            <html><head><style>p{color:red}</style><title>x</title></head><body><script>alert(1)</script>
            <p>Добрий&nbsp;день,<br>потрібно&#160;100 футболок.</p><img src="https://track.test/1.png">
            <table><tr><td>Розмір</td><td>L</td></tr></table>
            <a href="https://brevi.test/kp">Комерційна</a> <a href="javascript:alert(2)">погане</a></body></html>
            """;
        var letter = Parse($$$"""{"mimeType":"text/html","body":{"size":1,"data":"{{{Data(html)}}}"}}""");

        Assert.That(letter.Body, Is.EqualTo(
            "Добрий день,\nпотрібно 100 футболок.\n\nРозмір L\n\nКомерційна (https://brevi.test/kp) погане"));
    }

    [Test]
    public void SC14_a_windows_1251_letter_is_read_by_its_charset()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var letter = Parse($$$"""
            {"mimeType":"text/plain","headers":[{"name":"Content-Type","value":"text/plain; charset=windows-1251"}],
             "body":{"size":1,"data":"{{{Data("Привіт", Encoding.GetEncoding(1251))}}}"}}
            """);

        Assert.That(letter.Body, Is.EqualTo("Привіт"));
    }

    [Test]
    public void SC14_files_are_listed_and_a_signature_picture_is_inline()
    {
        var letter = Parse($$$"""
            {"mimeType":"multipart/mixed","parts":[
              {"partId":"0","mimeType":"multipart/alternative","parts":[
                {"partId":"0.0","mimeType":"text/plain","filename":"","body":{"size":2,"data":"{{{Data("  ")}}}"}},
                {"partId":"0.1","mimeType":"text/html","filename":"","body":{"size":2,"data":"{{{Data("<b>Так</b>")}}}"}}]},
              {"partId":"1","mimeType":"application/pdf","filename":"Рахунок.pdf","body":{"attachmentId":"A1","size":1000}},
              {"partId":"2","mimeType":"image/png","filename":"logo.png","headers":[{"name":"Content-ID","value":"<l>"}],"body":{"attachmentId":"A2","size":5}},
              {"partId":"3","mimeType":"message/rfc822","filename":"","body":{"attachmentId":"A3","size":7},"parts":[
                {"partId":"3.0","mimeType":"text/plain","filename":"","body":{"size":2,"data":"{{{Data("inner")}}}"}}]}]}
            """);

        Assert.Multiple(() =>
        {
            Assert.That(letter.Body, Is.EqualTo("Так"), "the empty plain form gives way to HTML");
            Assert.That(letter.Attachments.Select(x => (x.PartId, x.FileName, x.Size, x.IsInline)), Is.EqualTo(new[]
            {
                ("1", "Рахунок.pdf", 1000L, false), ("2", "logo.png", 5L, true), ("3", "лист.eml", 7L, false)
            }));
        });
    }

    [TestCase("""{"id":"1","internalDate":"5"}""")]
    [TestCase("""{"id":"1","payload":{"mimeType":"text/plain"}}""")]
    public void A_message_without_content_or_time_is_refused(string json) =>
        Assert.That(() => GmailLetterParser.Parse(JsonSerializer.Deserialize<GmailMessage>(json)!), Throws.InstanceOf<FormatException>());
}
