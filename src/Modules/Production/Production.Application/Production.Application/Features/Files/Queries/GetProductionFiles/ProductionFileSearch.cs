using System.Text.RegularExpressions;

namespace Production.Application.Features.Files.Queries.GetProductionFiles;

/// <summary>
/// The search box of «Файли виробничих завдань» as words (database rules 2.1): each word is a part of the file name
/// (the generated, trigram-indexed <c>SearchText</c>), and a word that reads as a task number («Ц-00012», «ц12»,
/// «12») may instead be the task's number.
/// </summary>
internal static partial class ProductionFileSearch
{
    public static IReadOnlyList<(string Pattern, int? Number)> Words(string? input) =>
        SearchWords.Words(input).Select(word => (SearchWords.Patterns(word).Single(), Number(word))).ToList();

    /// <summary>The task number a word names, or null.</summary>
    public static int? Number(string word)
    {
        var match = TaskNumber().Match(word);
        return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
               && number > 0
            ? number
            : null;
    }

    [GeneratedRegex(@"^(?:ц-?)?0*(\d{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex TaskNumber();
}
