using System.Text.RegularExpressions;

namespace Crm.Domain.Leads.Conversion;

/// <summary>
/// The phones and e-mails written in the free text of a lead, for its client card (LEAD-003 R-02, R-05). Ukrainian
/// mobile numbers become +380XXXXXXXXX; other numbers are taken only with a plus. What is not recognized stays on the lead.
/// </summary>
public readonly partial record struct LeadContacts
{
    /// <summary>The most phones and e-mails one contact of a client card keeps.</summary>
    public const int MaxCount = 10;

    private LeadContacts(IReadOnlyList<string> phones, IReadOnlyList<string> emails)
    {
        Phones = phones;
        Emails = emails;
    }

    public IReadOnlyList<string> Phones { get; }
    public IReadOnlyList<string> Emails { get; }

    public static LeadContacts Of(Lead lead)
    {
        var text = string.Join('\n', lead.Contacts, lead.WhomToCall, lead.Email);
        var emails = EmailPattern().Matches(text).Select(x => x.Value.TrimEnd('.', '-'))
            .DistinctBy(x => x.ToUpperInvariant()).Take(MaxCount).ToArray();
        var ukrainian = UkrainianPattern().Matches(text).Select(x => "+380" + Digits(x.Value)[^9..]);
        var foreign = ForeignPattern().Matches(UkrainianPattern().Replace(text, "\n")).Select(x => "+" + Digits(x.Value));
        var phones = ukrainian.Concat(foreign).Distinct(StringComparer.Ordinal).Take(MaxCount - emails.Length).ToArray();
        return new LeadContacts(phones, emails);
    }

    private static string Digits(string value) => new(value.Where(char.IsAsciiDigit).ToArray());

    [GeneratedRegex(@"[^\s,;:<>()""'/|]+@[^\s,;:<>()""'/|@]+\.[^\s,;:<>()""'/|@]+")]
    private static partial Regex EmailPattern();

    /// <summary>0XX XXX XX XX with or without +38; the code never starts with 00, 01 or 02, so a date is not a phone.</summary>
    [GeneratedRegex(@"(?<!\d)(?:\+?[ ]?3[ ]?8[ \-(]*)?0[ \-()]*[3-9](?:[ \-()]*\d){8}(?!\d)")]
    private static partial Regex UkrainianPattern();

    [GeneratedRegex(@"\+(?:[ \-()]*\d){8,15}(?!\d)")]
    private static partial Regex ForeignPattern();
}
