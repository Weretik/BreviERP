using System.Text.RegularExpressions;

namespace Crm.Application.Features.Leads.Shared.Emails;

/// <summary>The e-mails written in the free texts of a lead: «Email», «Контакти», «Кому дзвонити» (MAIL-001 R-04).</summary>
public static partial class LeadEmails
{
    /// <summary>Every address in the texts, lower case, without repeats.</summary>
    public static IReadOnlyList<string> Of(params string?[] texts) => texts.OfType<string>()
        .SelectMany(text => Address().Matches(text).Select(x => x.Value.ToLowerInvariant()))
        .Distinct(StringComparer.Ordinal).ToArray();

    [GeneratedRegex(@"[A-Za-z0-9][A-Za-z0-9._%+\-']*@[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?)+",
        RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Address();
}
