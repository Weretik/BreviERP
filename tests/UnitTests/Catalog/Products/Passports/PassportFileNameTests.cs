using Catalog.Application.Features.Product.Commands.AutoLinkSewingPassports;

namespace UnitTests.Catalog.Products.Passports;

/// <summary>Article numbers in passport file names (CAT-020 D-07).</summary>
public sealed class PassportFileNameTests
{
    [TestCaseSource(typeof(PassportDriveFileNames), nameof(PassportDriveFileNames.All))]
    public void Every_real_drive_name_gives_two_neighbouring_three_digit_articles(string fileName)
    {
        var numbers = PassportFileName.ArticleNumbers(fileName);

        Assert.That(numbers, Has.Count.EqualTo(2));
        Assert.That(numbers, Has.All.Length.EqualTo(3));
        Assert.That(int.Parse(numbers[1]), Is.EqualTo(int.Parse(numbers[0]) + 1));
    }

    [TestCase("ВЕРДЕ 246-247 — паспорт моделі.pdf", "246", "247")]
    [TestCase("ПУЛЬС 969–970 — паспорт моделі.pdf", "969", "970")]
    [TestCase("Костюм АЙГЕР orange 750-751 — паспорт моделі.pdf", "750", "751")]
    [TestCase("КУР’ЄР 600-601 — паспорт моделі.pdf", "600", "601")]
    [TestCase("C:\\drive\\МОДЕЛЬ 1200—1201.PDF", "1200", "1201")]
    public void Ranges_with_any_dash_give_both_ends(string fileName, string first, string second) =>
        Assert.That(PassportFileName.ArticleNumbers(fileName), Is.EqualTo(new[] { first, second }));

    [TestCase("паспорт моделі.pdf")]
    [TestCase("ЗРІСТ 48-50.pdf")]
    [TestCase("")]
    [TestCase(null)]
    public void Names_without_article_numbers_give_none(string? fileName) =>
        Assert.That(PassportFileName.ArticleNumbers(fileName), Is.Empty);
}
